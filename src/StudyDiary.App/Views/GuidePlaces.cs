// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Finds the controls that are marked with a target, for what lies over them:
/// the ring and the veil.
/// </summary>
internal static class GuidePlaces
{
    /// <summary>The marked controls that can be used now.</summary>
    public static IEnumerable<Control> Marked(GuideTarget target, Visual within) =>
        within.GetVisualDescendants().OfType<Control>().Where(control =>
            GuideRing.GetMarks(control) == target
            && control is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true });

    /// <summary>Where they are, less what is scrolled out of sight.</summary>
    public static IEnumerable<Rect> Of(GuideTarget target, Visual within, Visual seenFrom) =>
        Marked(target, within).Select(control => InSight(control, seenFrom)).OfType<Rect>();

    private static Rect? InSight(Control control, Visual seenFrom)
    {
        if (PlaceOf(control, seenFrom) is not { } place)
            return null;

        foreach (var scrolled in control.GetVisualAncestors().OfType<ScrollContentPresenter>())
        {
            if (PlaceOf(scrolled, seenFrom) is { } window)
                place = place.Intersect(window);
        }

        return place is { Width: > 0, Height: > 0 } ? place : null;
    }

    private static Rect? PlaceOf(Control control, Visual seenFrom) =>
        control.TranslatePoint(default, seenFrom) is { } corner ? new Rect(corner, control.Bounds.Size) : null;
}
