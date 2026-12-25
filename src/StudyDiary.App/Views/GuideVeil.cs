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
using Avalonia.Rendering;
using Avalonia.Threading;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Lies over the diary while a guide runs, with holes where it can be used. A
/// click anywhere else ends here, so nobody gets lost beside the guide (DESIGN
/// §10). What is held back is paler, so that it looks as it behaves.
/// </summary>
public sealed class GuideVeil : Control, ICustomHitTest
{
    public static readonly StyledProperty<GuideLine?> LineProperty =
        AvaloniaProperty.Register<GuideVeil, GuideLine?>(nameof(Line));

    public static readonly StyledProperty<bool> HoldsProperty =
        AvaloniaProperty.Register<GuideVeil, bool>(nameof(Holds));

    /// <summary>What it is made of: the colour of the page.</summary>
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<GuideVeil, IBrush?>(nameof(Fill));

    private const double Paleness = 0.5;
    private const double Gap = 2;
    private const double WheelStep = 50;

    private IReadOnlyList<Rect> _open = [];
    private IReadOnlyList<Rect> _clear = [];
    private bool _isDown;
    private GuideTarget? _broughtIntoView;

    static GuideVeil() => AffectsRender<GuideVeil>(FillProperty);

    public GuideVeil() => LayoutUpdated += (_, _) => Follow();

    public GuideLine? Line
    {
        get => GetValue(LineProperty);
        set => SetValue(LineProperty, value);
    }

    public bool Holds
    {
        get => GetValue(HoldsProperty);
        set => SetValue(HoldsProperty, value);
    }

    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>Someone clicked where the guide holds the diary back.</summary>
    public event Action? Refused;

    /// <summary>
    /// True while it holds something back. Not where the line asks for something
    /// that is nowhere to be seen: a guide may be wrong, but never a trap.
    /// </summary>
    internal bool IsDown => _isDown;

    /// <summary>Whether this can be used now.</summary>
    internal bool LetsUse(Visual control) =>
        !_isDown || (Line is { } line && control.GetSelfAndVisualAncestors().OfType<Control>()
            .Any(at => GuideRing.GetMarks(at) is { } mark && line.InUse.Contains(mark)));

    // Avalonia asks this before it asks for what is drawn.
    public bool HitTest(Point point) => _isDown && !_open.Any(place => place.Contains(point));

    public override void Render(DrawingContext context)
    {
        if (!_isDown || Fill is not { } fill)
            return;

        var holes = new GeometryGroup { FillRule = FillRule.NonZero };
        foreach (var place in _clear)
            holes.Children.Add(new RectangleGeometry(place.Inflate(Gap), 9, 9));

        using (context.PushOpacity(Paleness))
        {
            context.DrawGeometry(fill, null, new CombinedGeometry(
                GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(Bounds.Size)), holes));
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LineProperty || change.Property == HoldsProperty)
            Follow();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        e.Handled = true;
        Refused?.Invoke();
    }

    // To look is no way to get lost, so everything can still be scrolled. The
    // wheel is heard here and not below, so it is passed on by hand.
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var under = this.GetVisualParent()?.GetVisualDescendants().OfType<ScrollViewer>().LastOrDefault(scroller =>
            scroller.IsEffectivelyVisible && scroller.Extent.Height > scroller.Viewport.Height
            && new Rect(scroller.Bounds.Size).Contains(e.GetPosition(scroller)));
        if (under is not null)
            under.Offset = under.Offset.WithY(under.Offset.Y - e.Delta.Y * WheelStep);
        e.Handled = true;
    }

    // Anything that shows, hides or moves a control ends in a layout.
    private void Follow()
    {
        IReadOnlyList<Rect> open = [], clear = [];
        var isDown = false;
        if (Holds && Line is { } line && this.GetVisualParent() is { } diary)
        {
            BringIntoView(line, diary);
            open = [.. line.InUse.SelectMany(target => GuidePlaces.Of(target, diary, seenFrom: this))];
            clear = line.Target is { } target ? [.. open, .. GuidePlaces.Of(target, diary, seenFrom: this)] : open;
            isDown = open.Count > 0 || line.Button is not null;
        }

        if (isDown == _isDown && open.SequenceEqual(_open) && clear.SequenceEqual(_clear))
            return;

        (_isDown, _open, _clear) = (isDown, open, clear);
        InvalidateVisual();
    }

    // In a small window what the guide speaks of may be out of sight. Once: after
    // that it may be scrolled away again.
    private void BringIntoView(GuideLine line, Visual diary)
    {
        if (line.Target is not { } target)
        {
            _broughtIntoView = null;
            return;
        }

        if (_broughtIntoView == target || GuidePlaces.Marked(target, diary).FirstOrDefault() is not { } control)
            return;

        _broughtIntoView = target;
        // Not in the middle of a layout, which scrolling would begin again.
        Dispatcher.UIThread.Post(control.BringIntoView);
    }
}
