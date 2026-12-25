// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace StudyDiary.App.Views;

/// <summary>
/// The keys that save on every sheet: Ctrl+Enter, as in quick capture, and
/// Ctrl+S, which hands know from other programs.
/// </summary>
internal static class SaveKeys
{
    private static readonly KeyGesture Shown = new(Key.Enter, KeyModifiers.Control);
    private static readonly KeyGesture Known = new(Key.S, KeyModifiers.Control);

    /// <summary>
    /// Has the keys do on <paramref name="sheet"/> what its button does, and
    /// only while the button can be pressed.
    /// </summary>
    public static void AddTo(Control sheet, Button button)
    {
        ToolTip.SetTip(button, "Ctrl+Enter");
        // Before a text box makes a line break of Enter.
        sheet.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Handled || !(Shown.Matches(e) || Known.Matches(e)))
                return;

            if (button.IsEffectivelyEnabled)
                button.Command?.Execute(null);
            e.Handled = true;
        }
    }
}
