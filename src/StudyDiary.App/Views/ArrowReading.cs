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
using Avalonia.VisualTree;

namespace StudyDiary.App.Views;

/// <summary>
/// Lets the arrow keys read on in a page that has the keyboard. Avalonia's own
/// scroll viewer knows only the keys for a whole page.
/// </summary>
internal static class ArrowReading
{
    private const double Step = 60;

    // An attached property: a value that one class keeps on another's control.
    private static readonly AttachedProperty<Func<InputElement?>?> BesideProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Func<InputElement?>?>("Beside", typeof(ArrowReading));

    /// <summary>
    /// The same for a page with what is done next outside of it.
    /// </summary>
    /// <param name="beside">Where the keyboard starts while there is no need to scroll and no button on the page.</param>
    public static void AddTo(ScrollViewer page, Func<InputElement?> beside)
    {
        page.SetValue(BesideProperty, beside);
        AddTo(page);
    }

    public static void AddTo(ScrollViewer page) => page.KeyDown += (_, e) =>
    {
        // Not from a button or a list on the page.
        if (e.Handled || !page.IsFocused || e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Up or Key.Down))
            return;

        var to = Math.Clamp(page.Offset.Y + (e.Key == Key.Down ? Step : -Step), 0, LastOffset(page));
        if (to != page.Offset.Y)
        {
            page.Offset = page.Offset.WithY(to);
            e.Handled = true;
        }
        // Read to its end, and on to the buttons in sight.
        else if (e.Key == Key.Down && FirstButtonOn(page) is { } button)
        {
            button.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
    };

    /// <summary>
    /// Where the keyboard starts on a page: on the page itself while there is
    /// more to read than is in sight, and otherwise on its first button.
    /// </summary>
    public static InputElement StartOn(ScrollViewer page) =>
        LastOffset(page) > 0 ? page : FirstButtonOn(page) ?? page.GetValue(BesideProperty)?.Invoke() ?? page;

    private static double LastOffset(ScrollViewer page) => Math.Max(0, page.Extent.Height - page.Viewport.Height);

    // The one that says it is the first of them, or else the topmost.
    private static InputElement? FirstButtonOn(ScrollViewer page) =>
        page.GetVisualDescendants().OfType<InputElement>().OrderByDescending(control => control.Classes.Contains("first")).FirstOrDefault(control =>
            control is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }
            && XYFocus.GetNavigationModes(control) != XYFocusNavigationModes.Disabled
            && control.TranslatePoint(default, page) is { Y: >= 0 } place && place.Y < page.Viewport.Height);
}
