// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A graph, drawn in the colours of the theme. With one curve it does not say
/// which formula it is, not even to a screen reader: that may be the answer.
/// With more it has to, or nobody could tell them apart. A surface can be
/// turned, with the mouse or with the arrow keys.
/// </summary>
public sealed class GraphPicture : Control
{
    public static readonly StyledProperty<GraphPlot?> PlotProperty =
        AvaloniaProperty.Register<GraphPicture, GraphPlot?>(nameof(Plot));

    public static readonly StyledProperty<string> AcrossProperty =
        AvaloniaProperty.Register<GraphPicture, string>(nameof(Across), "");

    public static readonly StyledProperty<string> UpProperty =
        AvaloniaProperty.Register<GraphPicture, string>(nameof(Up), "");

    public static readonly StyledProperty<string> ThirdNameProperty =
        AvaloniaProperty.Register<GraphPicture, string>(nameof(ThirdName), "");

    // Whoever is bound to these gets to know when the user turns the surface.
    public static readonly StyledProperty<double> TurnProperty =
        AvaloniaProperty.Register<GraphPicture, double>(nameof(Turn), Graph.FirstTurn, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> TiltProperty =
        AvaloniaProperty.Register<GraphPicture, double>(nameof(Tilt), Graph.FirstTilt, defaultBindingMode: BindingMode.TwoWay);

    // A direct property, which no style can set: only the picture knows it.
    public static readonly DirectProperty<GraphPicture, string?> ReadingProperty =
        AvaloniaProperty.RegisterDirect<GraphPicture, string?>(nameof(Reading), picture => picture.Reading);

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

    public static readonly StyledProperty<IBrush?> CardProperty =
        AvaloniaProperty.Register<GraphPicture, IBrush?>(nameof(Card));

    private const double Gap = 8, KeyLine = 26;

    // Degrees for each length the mouse moves, and for each press of a key.
    private const double TurnSpeed = 0.55, TiltSpeed = 0.45, KeyStep = 6;

    private readonly PixelPicture _pixels = new();
    private Func<Point, Point?>? _placeAt;
    private Point? _draggedFrom;
    private string? _reading;

    static GraphPicture()
    {
        AffectsMeasure<GraphPicture>(PlotProperty, TextElement.FontFamilyProperty);
        AffectsRender<GraphPicture>(
            PlotProperty, AcrossProperty, UpProperty, ThirdNameProperty, TurnProperty, TiltProperty,
            FirstProperty, SecondProperty, ThirdProperty, GridProperty, AxisProperty, CardProperty, TextElement.ForegroundProperty);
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

    /// <summary>The name of the height or of the colours, or nothing.</summary>
    public string ThirdName
    {
        get => GetValue(ThirdNameProperty);
        set => SetValue(ThirdNameProperty, value);
    }

    /// <summary>How far a surface is turned, in degrees.</summary>
    public double Turn
    {
        get => GetValue(TurnProperty);
        set => SetValue(TurnProperty, value);
    }

    /// <summary>How far from above it is seen, in degrees.</summary>
    public double Tilt
    {
        get => GetValue(TiltProperty);
        set => SetValue(TiltProperty, value);
    }

    /// <summary>The numbers at the place the mouse points at, or null.</summary>
    public string? Reading
    {
        get => _reading;
        private set => SetAndRaise(ReadingProperty, ref _reading, value);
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

    /// <summary>The colour of what the graph lies on, or one like it. The colours of heights stand out from it.</summary>
    public IBrush? Card
    {
        get => GetValue(CardProperty);
        set => SetValue(CardProperty, value);
    }

    private bool IsSurface => Plot is FieldPlot { IsSurface: true };

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PlotProperty)
            return;

        Focusable = IsSurface;
        Cursor = IsSurface ? new Cursor(StandardCursorType.Hand) : null;
        AutomationProperties.SetHelpText(this, IsSurface ? "The arrow keys turn it" : "");
    }

    // As wide as it may be, and never higher than the place it is in.
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Plot is not { } plot)
            return default;

        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 480;
        // What is round is larger with more height.
        var heightForWidth = plot is PlanePlot { IsRound: false } ? 0.6 : 0.72;
        return new(width, Math.Min(width * heightForWidth + KeyHeight(width), availableSize.Height));
    }

    public override void Render(DrawingContext context)
    {
        _placeAt = null;
        if (Plot is not { } plot || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        // The mouse is only heard where something is drawn.
        context.FillRectangle(Brushes.Transparent, new(Bounds.Size));
        var ink = Ink();
        _placeAt = GraphPainter.For(
            plot, context, ink, new(0, 0, Bounds.Width, Math.Max(0, Bounds.Height - KeyHeight(Bounds.Width))),
            new(Across, Up, ThirdName), _pixels, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1, Turn, Tilt).Paint();

        foreach (var (i, text, place) in Key(Bounds.Width))
        {
            var y = Bounds.Height - KeyHeight(Bounds.Width) + place.Y;
            context.DrawLine(ink.PenOf(i), new(place.X, y + text.Height / 2), new(place.X + KeyLine, y + text.Height / 2));
            context.DrawText(text, new(place.X + KeyLine + Gap, y));
        }
    }

    private GraphInk Ink() => new(
        [First, Second, Third], TextElement.GetForeground(this), Grid, Axis,
        new GraphColours(ColourOf(First), ColourOf(Card)), TextElement.GetFontFamily(this));

    internal static uint ColourOf(IBrush? brush) => (brush as ISolidColorBrush)?.Color.ToUInt32() ?? 0xFFFFFFFF;

    // Which curve is which, under the graph. As many beside each other as fit.
    private List<(int Curve, FormattedText Text, Point Place)> Key(double width)
    {
        var key = new List<(int, FormattedText, Point)>();
        var (label, curves) = Plot switch
        {
            PlanePlot plane => ("y = ", plane.Curves),
            PolarPlot polar => ("r = ", polar.Curves),
            _ => ("", []),
        };
        if (curves.Length < 2)
            return key;

        var ink = Ink();
        var (x, y) = (0.0, Gap);
        for (var i = 0; i < curves.Length; i++)
        {
            var text = ink.Words(label + curves[i].Formula, ink.Text, Math.Max(width - KeyLine - Gap, 1));
            var needed = KeyLine + Gap + text.Width;
            if (x > 0 && x + needed > width)
                (x, y) = (0, y + text.Height);
            key.Add((i, text, new(x, y)));
            x += needed + 3 * Gap;
        }

        return key;
    }

    private double KeyHeight(double width) => Key(width) is [.., var last] ? last.Place.Y + last.Text.Height : 0;

    // Turning, and pointing at a place

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsSurface || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        _draggedFrom = e.GetPosition(this);
        // Until it is let go, also outside. A finger would scroll the page.
        e.Pointer.Capture(this);
        e.PreventGestureRecognition();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var at = e.GetPosition(this);
        if (_draggedFrom is { } from)
        {
            _draggedFrom = at;
            TurnBy((from.X - at.X) * TurnSpeed, (at.Y - from.Y) * TiltSpeed);
            e.Handled = true;
        }
        else
        {
            Reading = _placeAt?.Invoke(at) is { } place ? Plot?.ReadingAt(place.X, place.Y) : null;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_draggedFrom is null)
            return;

        _draggedFrom = null;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _draggedFrom = null;
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Reading = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsSurface || e.KeyModifiers != KeyModifiers.None)
            return;

        switch (e.Key)
        {
            case Avalonia.Input.Key.Left:
                TurnBy(KeyStep, 0);
                break;
            case Avalonia.Input.Key.Right:
                TurnBy(-KeyStep, 0);
                break;
            case Avalonia.Input.Key.Up:
                TurnBy(0, -KeyStep);
                break;
            case Avalonia.Input.Key.Down:
                TurnBy(0, KeyStep);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    // SetCurrentValue and not SetValue, which would cut a binding.
    private void TurnBy(double turn, double tilt)
    {
        SetCurrentValue(TurnProperty, ((Turn + turn) % 360 + 360) % 360);
        SetCurrentValue(TiltProperty, Math.Clamp(Tilt + tilt, SurfaceEye.LeastTilt, SurfaceEye.MostTilt));
    }

    // Its pixels are not .NET's memory, which would be cleared up by itself.
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _pixels.Dispose();
    }
}
