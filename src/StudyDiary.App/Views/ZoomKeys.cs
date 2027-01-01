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
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The keys and the mouse wheel that make a text larger or smaller, as in a
/// browser: +, − and 0 with a modifier held down, and the wheel with Ctrl.
/// </summary>
internal static class ZoomKeys
{
    /// <summary>Does what the key asks. False for any other key.</summary>
    /// <param name="modifier">What has to be held down with it.</param>
    public static bool Do(KeyEventArgs pressed, KeyModifiers modifier, IZoom zoom)
    {
        // On many keyboards + is typed with Shift.
        if ((pressed.KeyModifiers & ~KeyModifiers.Shift) != modifier)
            return false;

        switch (pressed)
        {
            case { Key: Key.Add or Key.OemPlus }:
                zoom.Larger();
                return true;

            case { Key: Key.Subtract or Key.OemMinus }:
                zoom.Smaller();
                return true;

            // By its place too: on a French keyboard the key marked 0 types "à".
            case { Key: Key.D0 or Key.NumPad0 } or { PhysicalKey: PhysicalKey.Digit0 }:
                zoom.Reset();
                return true;

            default:
                return false;
        }
    }

    /// <summary>Has Ctrl and the wheel over <paramref name="text"/> change its size.</summary>
    public static void HearWheel(Control text, Func<IZoom?> zoom) =>
        // Before it scrolls.
        text.AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
        {
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.Delta.Y == 0 || zoom() is not { } found)
                return;

            if (e.Delta.Y > 0)
                found.Larger();
            else
                found.Smaller();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
}
