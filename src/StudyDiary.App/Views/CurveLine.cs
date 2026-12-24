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

namespace StudyDiary.App.Views;

/// <summary>A short piece of a graph's curve, beside its formula.</summary>
public sealed class CurveLine : Control
{
    public static readonly StyledProperty<int> NumberProperty = AvaloniaProperty.Register<CurveLine, int>(nameof(Number));

    public static readonly StyledProperty<IBrush?> FirstProperty = GraphPicture.FirstProperty.AddOwner<CurveLine>();

    public static readonly StyledProperty<IBrush?> SecondProperty = GraphPicture.SecondProperty.AddOwner<CurveLine>();

    public static readonly StyledProperty<IBrush?> ThirdProperty = GraphPicture.ThirdProperty.AddOwner<CurveLine>();

    static CurveLine() => AffectsRender<CurveLine>(NumberProperty, FirstProperty, SecondProperty, ThirdProperty);

    /// <summary>Which curve it is, from 0.</summary>
    public int Number
    {
        get => GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }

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

    public override void Render(DrawingContext context)
    {
        var brush = Number switch { 0 => First, 1 => Second, _ => Third };
        var y = Bounds.Height / 2;
        context.DrawLine(
            new Pen(brush, 2.6, GraphPicture.DashOf(Number), PenLineCap.Round), new Point(1.5, y), new Point(Bounds.Width - 1.5, y));
    }
}
