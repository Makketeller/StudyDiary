// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;

namespace StudyDiary.App.Views;

/// <summary>
/// Lets the arrow keys read on in a page that has the keyboard. Avalonia's own
/// scroll viewer knows only the keys for a whole page.
/// </summary>
internal static class ArrowReading
{
    private const double Step = 60;

    public static void AddTo(ScrollViewer page) => page.KeyDown += (_, e) =>
    {
        // Not from a button or a list on the page.
        if (e.Handled || !page.IsFocused || e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Up or Key.Down))
            return;

        var last = Math.Max(0, page.Extent.Height - page.Viewport.Height);
        var to = page.Offset.Y + (e.Key == Key.Down ? Step : -Step);
        page.Offset = page.Offset.WithY(Math.Clamp(to, 0, last));
        e.Handled = true;
    };
}
