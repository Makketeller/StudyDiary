// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A graph, drawn in the colours of the theme. With one curve it does not say
/// which formula it is, not even to a screen reader: that may be the answer.
/// With more it has to, or nobody could tell them apart.
/// </summary>
public sealed class GraphPicture : Control
{
    public static readonly StyledProperty<GraphPlot?> PlotProperty =
        AvaloniaProperty.Register<GraphPicture, GraphPlot?>(nameof(Plot));

    public static readonly StyledProperty<string> AcrossProperty =
        AvaloniaProperty.Register<GraphPicture, string>(nameof(Across), "");

    public static readonly StyledProperty<string> UpProperty =
        AvaloniaProperty.Register<GraphPicture, string>(nameof(Up), "");

    public static readonly StyledProperty<IBrush?> FirstProperty =
        AvaloniaProperty.Register<GraphPicture, IBrush?>(nameof(First));

    public static readonly StyledProperty<IBrush?> SecondProperty =
        AvaloniaProperty.Register<GraphPicture, IBrush?>(nameof(Second));

    public static readonly StyledProperty<IBrush?> ThirdProperty =
        AvaloniaProperty.Register<GraphPicture, IBrush?>(nameof(Third));

    public static readonly StyledProperty<IBrush?> GridProperty =
        AvaloniaProperty.Register<GraphPicture, IBrush?>(nameof(Grid));

    public static readonly StyledProperty<IBrush?> AxisProperty =
        AvaloniaProperty.Register<GraphPicture, IBrush?>(nameof(Axis));

    private const double LetterSize = 13, Thickness = 2.2, Gap = 8, KeyLine = 26, HeightForWidth = 0.6;

    static GraphPicture()
    {
        AffectsMeasure<GraphPicture>(PlotProperty, AcrossProperty, UpProperty, TextElement.FontFamilyProperty);
        AffectsRender<GraphPicture>(
            PlotProperty, AcrossProperty, UpProperty, FirstProperty, SecondProperty, ThirdProperty, GridProperty, AxisProperty,
            TextElement.ForegroundProperty);
    }

    public GraphPicture() => AutomationProperties.SetName(this, "A graph");

    public GraphPlot? Plot
    {
        get => GetValue(PlotProperty);
        set => SetValue(PlotProperty, value);
    }

    /// <summary>The name under the graph, or nothing.</summary>
    public string Across
    {
        get => GetValue(AcrossProperty);
        set => SetValue(AcrossProperty, value);
    }

    /// <summary>The name beside it, or nothing.</summary>
    public string Up
    {
        get => GetValue(UpProperty);
        set => SetValue(UpProperty, value);
    }

    /// <summary>The colour of the first curve.</summary>
    public IBrush? First
    {
        get => GetValue(FirstProperty);
        set => SetValue(FirstProperty, value);
    }

    public IBrush? Second
    {
        get => GetValue(SecondProperty);
        set => SetValue(SecondProperty, value);
    }

    public IBrush? Third
    {
        get => GetValue(ThirdProperty);
        set => SetValue(ThirdProperty, value);
    }

    /// <summary>The colour of the lines behind the curves.</summary>
    public IBrush? Grid
    {
        get => GetValue(GridProperty);
        set => SetValue(GridProperty, value);
    }

    /// <summary>The colour of the lines through 0 and of the numbers.</summary>
    public IBrush? Axis
    {
        get => GetValue(AxisProperty);
        set => SetValue(AxisProperty, value);
    }

    /// <summary>
    /// How the line of a curve is broken, so that nobody has to tell curves
    /// apart by their colour.
    /// </summary>
    public static IDashStyle? DashOf(int curve) => curve switch
    {
        0 => null,
        1 => new DashStyle([4, 3], 0),
        _ => new DashStyle([0.5, 2.5], 0),
    };

    // As wide as it may be, and never higher than the place it is in.
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Plot is null)
            return default;

        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 480;
        return new(width, Math.Min(width * HeightForWidth + KeyHeight(width), availableSize.Height));
    }

    public override void Render(DrawingContext context)
    {
        if (Plot is not { } plot)
            return;

        var ink = TextElement.GetForeground(this);
        var across = Across.Length > 0 ? Words(Across, ink, Bounds.Width) : null;
        var up = Up.Length > 0 ? Words(Up, ink, Bounds.Height) : null;
        var line = Words("0", Axis).Height;

        // From the outside in: the names, the numbers, and the curves in what is left.
        var bottom = Bounds.Height - KeyHeight(Bounds.Width) - (across is null ? 0 : across.Height + Gap / 2) - line - Gap;
        var top = line / 2;
        if (bottom - top < line)
            return;

        var heights = plot.MarksUp((int)Math.Clamp((bottom - top) / 50, 2, 8)).Select(mark => (mark.At, Text: Words(mark.Text, Axis))).ToList();
        var left = (up is null ? 0 : up.Height + Gap / 2) + heights.Select(mark => mark.Text.Width).DefaultIfEmpty(0).Max() + Gap;
        // Half of the last number stands out on the right.
        var right = Bounds.Width - 2 * Gap;
        if (right - left < line)
            return;

        var area = new Rect(left, top, right - left, bottom - top);
        var widths = plot.MarksAcross((int)Math.Clamp(area.Width / 60, 2, 10)).Select(mark => (mark.At, Text: Words(mark.Text, Axis))).ToList();

        // Whole pixels, so that a thin line is one pixel and not two pale ones.
        var thin = new Pen(Grid);
        foreach (var (at, text) in widths)
        {
            var x = Math.Round(X(at)) + 0.5;
            context.DrawLine(thin, new(x, area.Top), new(x, area.Bottom));
            context.DrawText(text, new(Math.Clamp(x - text.Width / 2, 0, Math.Max(0, Bounds.Width - text.Width)), area.Bottom + Gap / 2));
        }

        foreach (var (at, text) in heights)
        {
            var y = Math.Round(Y(at)) + 0.5;
            context.DrawLine(thin, new(area.Left, y), new(area.Right, y));
            context.DrawText(text, new(area.Left - Gap - text.Width, y - text.Height / 2));
        }

        var axis = new Pen(Axis);
        if (plot.Left <= 0 && plot.Right >= 0)
            context.DrawLine(axis, new(Math.Round(X(0)) + 0.5, area.Top), new(Math.Round(X(0)) + 0.5, area.Bottom));
        if (plot.Bottom <= 0 && plot.Top >= 0)
            context.DrawLine(axis, new(area.Left, Math.Round(Y(0)) + 0.5), new(area.Right, Math.Round(Y(0)) + 0.5));

        if (across is not null)
            context.DrawText(across, new(area.Center.X - Math.Min(across.Width / 2, area.Center.X), area.Bottom + Gap / 2 + line));
        if (up is not null)
        {
            var middle = Math.Clamp(area.Center.Y + up.Width / 2, up.Width, Math.Max(up.Width, Bounds.Height));
            using (context.PushTransform(Matrix.CreateRotation(-Math.PI / 2) * Matrix.CreateTranslation(0, middle)))
                context.DrawText(up, default);
        }

        using (context.PushClip(area.Inflate(Thickness / 2)))
        {
            for (var i = 0; i < plot.Curves.Length; i++)
            {
                var pen = PenOf(i);
                foreach (var piece in plot.Curves[i].Lines)
                    context.DrawGeometry(null, pen, new PolylineGeometry(piece.Select(point => new Point(X(point.X), Y(point.Y))), isFilled: false));
            }
        }

        foreach (var (i, text, place) in Key(Bounds.Width))
        {
            var y = Bounds.Height - KeyHeight(Bounds.Width) + place.Y;
            context.DrawLine(PenOf(i), new(place.X, y + text.Height / 2), new(place.X + KeyLine, y + text.Height / 2));
            context.DrawText(text, new(place.X + KeyLine + Gap, y));
        }

        double X(double x) => area.Left + (x - plot.Left) / (plot.Right - plot.Left) * area.Width;

        double Y(double y) => area.Bottom - (y - plot.Bottom) / (plot.Top - plot.Bottom) * area.Height;
    }

    private Pen PenOf(int curve) => new(
        curve switch { 0 => First, 1 => Second, _ => Third }, Thickness, DashOf(curve), PenLineCap.Round, PenLineJoin.Round);

    // Which curve is which, under the graph. As many beside each other as fit.
    private List<(int Curve, FormattedText Text, Point Place)> Key(double width)
    {
        var key = new List<(int, FormattedText, Point)>();
        if (Plot is not { Curves.Length: > 1 } plot)
            return key;

        var (x, y) = (0.0, (double)Gap);
        for (var i = 0; i < plot.Curves.Length; i++)
        {
            var text = Words("y = " + plot.Curves[i].Formula, TextElement.GetForeground(this), Math.Max(width - KeyLine - Gap, 1));
            var needed = KeyLine + Gap + text.Width;
            if (x > 0 && x + needed > width)
                (x, y) = (0, y + text.Height);
            key.Add((i, text, new(x, y)));
            x += needed + 3 * Gap;
        }

        return key;
    }

    private double KeyHeight(double width) => Key(width) is [.., var last] ? last.Place.Y + last.Text.Height : 0;

    private FormattedText Words(string text, IBrush? brush, double? room = null)
    {
        var words = new FormattedText(
            text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), LetterSize, brush);
        if (room is { } most)
        {
            words.MaxLineCount = 1;
            words.Trimming = TextTrimming.CharacterEllipsis;
            words.MaxTextWidth = Math.Max(most, 1);
        }

        return words;
    }
}
