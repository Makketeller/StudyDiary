// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>The curve on the button of a ready-made graph, without axes or numbers.</summary>
public sealed class StartCurve : Control
{
    public static readonly StyledProperty<IBrush?> StrokeProperty = AvaloniaProperty.Register<StartCurve, IBrush?>(nameof(Stroke));

    private GraphPlot? _plot;

    static StartCurve() => AffectsRender<StartCurve>(StrokeProperty);

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        _plot = DataContext is GraphStart start ? GraphPlot.Of(new([start.Formula], start.From, start.To), out _) : null;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_plot is not { } plot)
            return;

        var pen = new Pen(Stroke, 2, lineJoin: PenLineJoin.Round);
        foreach (var line in plot.Curves.SelectMany(curve => curve.Lines))
            context.DrawGeometry(null, pen, new PolylineGeometry(line.Select(At), isFilled: false));

        Point At(GraphPoint point) => new(
            (point.X - plot.Left) / (plot.Right - plot.Left) * Bounds.Width,
            (plot.Top - point.Y) / (plot.Top - plot.Bottom) * Bounds.Height);
    }
}
