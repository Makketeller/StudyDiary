// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;

namespace StudyDiary.App.Views;

/// <summary>
/// Where tooltips open. Avalonia puts one a little below the mouse. Without room
/// there, at the bottom of the screen, it goes above instead, but is still moved
/// down by that little, and so lies under the mouse and takes it from the
/// button. That closes it, the button has the mouse again, and so on.
/// </summary>
internal static class Tooltips
{
    // Past the arrow of the mouse.
    private const double BesideTheMouse = 14;

    /// <summary>
    /// For every control in the app: a class handler hears the event wherever it
    /// is raised, so no view has to think of it.
    /// </summary>
    public static void KeepClearOfTheMouse() =>
        ToolTip.ToolTipOpeningEvent.AddClassHandler<Control>((control, _) => Place(control));

    // A button is small, so its tooltip can keep clear of all of it: below, or
    // above where there is no room. A page or a text is not, and there it opens
    // beside the mouse.
    private static void Place(Control control)
    {
        if (control is Button)
        {
            ToolTip.SetPlacement(control, PlacementMode.Bottom);
            ToolTip.SetVerticalOffset(control, 0);
        }
        else
        {
            ToolTip.SetHorizontalOffset(control, BesideTheMouse);
        }
    }
}
