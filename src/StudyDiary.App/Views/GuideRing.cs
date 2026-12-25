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
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The ring around what a guide says to press. It lies over the whole diary,
/// looks among its neighbours there for the controls that are marked with the
/// target, and goes around those that can be pressed now. So a guide needs no
/// knowledge of the views, and a view only a mark in its XAML.
/// </summary>
public sealed class GuideRing : Control
{
    /// <summary>What a control is to the guides.</summary>
    public static readonly AttachedProperty<GuideTarget?> MarksProperty =
        AvaloniaProperty.RegisterAttached<GuideRing, Control, GuideTarget?>("Marks");

    public static readonly StyledProperty<GuideTarget?> TargetProperty =
        AvaloniaProperty.Register<GuideRing, GuideTarget?>(nameof(Target));

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<GuideRing, IBrush?>(nameof(Stroke));

    private const double Thickness = 3;
    private const double CalledThickness = 6;
    private const double Gap = 2;

    private Rect? _around;
    private bool _isCalled;

    static GuideRing()
    {
        AffectsRender<GuideRing>(StrokeProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<GuideRing>(false);
    }

    public GuideRing() => LayoutUpdated += (_, _) => Follow();

    public GuideTarget? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    /// <summary>Broader for a moment, for someone who clicked beside it.</summary>
    internal bool IsCalled
    {
        get => _isCalled;
        set
        {
            _isCalled = value;
            InvalidateVisual();
        }
    }

    public static GuideTarget? GetMarks(Control control) => control.GetValue(MarksProperty);

    public static void SetMarks(Control control, GuideTarget? value) => control.SetValue(MarksProperty, value);

    public override void Render(DrawingContext context)
    {
        if (_around is { } around && Stroke is { } stroke)
        {
            var thickness = _isCalled ? CalledThickness : Thickness;
            context.DrawRectangle(null, new Pen(stroke, thickness), around.Inflate(Gap + thickness / 2), 9, 9);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TargetProperty)
            Follow();
    }

    // Anything that shows, hides or moves a control ends in a layout.
    private void Follow()
    {
        var around = Find();
        if (around == _around)
            return;

        _around = around;
        InvalidateVisual();
    }

    // One target can be two buttons side by side, such as Pass and Fail.
    private Rect? Find() =>
        Target is { } target && this.GetVisualParent() is { } parent
            ? GuidePlaces.Of(target, parent, seenFrom: this).Aggregate((Rect?)null, (around, place) => around?.Union(place) ?? place)
            : null;
}
