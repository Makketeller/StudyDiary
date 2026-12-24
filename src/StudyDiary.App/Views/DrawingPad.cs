// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A place to draw in, with a mouse, a pen or a finger. It shows the strokes it
/// is given and says when a new one is done. All places in it are parts of its
/// width, so what is drawn means the same at any size.
/// </summary>
public sealed class DrawingPad : Control
{
    public static readonly StyledProperty<IReadOnlyList<IReadOnlyList<InkPoint>>> StrokesProperty =
        AvaloniaProperty.Register<DrawingPad, IReadOnlyList<IReadOnlyList<InkPoint>>>(nameof(Strokes), []);

    public static readonly StyledProperty<IBrush?> InkProperty =
        AvaloniaProperty.Register<DrawingPad, IBrush?>(nameof(Ink));

    private const double Thickness = 4;

    private List<InkPoint>? _current;

    static DrawingPad() => AffectsRender<DrawingPad>(StrokesProperty, InkProperty);

    /// <summary>A stroke is done: the pen is up again.</summary>
    public event Action<IReadOnlyList<InkPoint>>? Drawn;

    public IReadOnlyList<IReadOnlyList<InkPoint>> Strokes
    {
        get => GetValue(StrokesProperty);
        set => SetValue(StrokesProperty, value);
    }

    public IBrush? Ink
    {
        get => GetValue(InkProperty);
        set => SetValue(InkProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        // Something to hit: a control is only pressed where it has drawn.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

        var pen = new Pen(Ink, Thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        foreach (var stroke in Strokes)
            Draw(context, pen, stroke);
        if (_current is not null)
            Draw(context, pen, _current);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_current is not null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        e.Pointer.Capture(this);
        _current = [At(e)];
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_current is null || e.Pointer.Captured != this)
            return;

        _current.Add(At(e));
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Finish();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Finish();
    }

    private void Finish()
    {
        if (_current is not { } stroke)
            return;

        _current = null;
        InvalidateVisual();
        Drawn?.Invoke(stroke);
    }

    private InkPoint At(PointerEventArgs e)
    {
        var place = e.GetPosition(this);
        return new(place.X / Bounds.Width, place.Y / Bounds.Width);
    }

    private void Draw(DrawingContext context, Pen pen, IReadOnlyList<InkPoint> stroke)
    {
        var points = stroke.Select(point => new Point(point.X * Bounds.Width, point.Y * Bounds.Width)).ToList();
        if (points.Count == 1)
        {
            context.DrawEllipse(Ink, null, points[0], Thickness / 2, Thickness / 2);
            return;
        }

        context.DrawGeometry(null, pen, new PolylineGeometry(points, isFilled: false));
    }
}
