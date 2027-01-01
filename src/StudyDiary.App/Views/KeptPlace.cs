// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;

namespace StudyDiary.App.Views;

/// <summary>Keeps what is being read in sight while its size changes.</summary>
internal static class KeptPlace
{
    /// <summary>
    /// Makes a change that lays the content out anew, larger or smaller, and
    /// scrolls to where what was at the top of the view has gone.
    /// </summary>
    public static void While(ScrollViewer? scroller, Action change)
    {
        var before = scroller?.Extent.Height ?? 0;
        var top = scroller?.Offset.Y ?? 0;
        change();
        if (scroller is null || before == 0 || top == 0)
            return;

        scroller.UpdateLayout();
        scroller.Offset = new Vector(
            scroller.Offset.X,
            Math.Clamp(top * scroller.Extent.Height / before, 0, Math.Max(0, scroller.Extent.Height - scroller.Viewport.Height)));
    }
}
