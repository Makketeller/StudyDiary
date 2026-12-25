// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Input;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Where the keyboard is while a guide holds the diary.</summary>
internal enum KeyboardPlace
{
    /// <summary>In the guide's own box.</summary>
    Box,

    /// <summary>In something the guide lets be used.</summary>
    InUse,

    Elsewhere,
}

/// <summary>
/// Which keys go through while a guide holds the diary. A shortcut does the
/// same as a button, so it works when its button does.
/// </summary>
internal static class GuideKeys
{
    private const KeyModifiers ControlShift = KeyModifiers.Control | KeyModifiers.Shift;

    // Those of the buttons that the Tab key does not reach, or that are pressed
    // from where one writes. The menu is reached with Tab.
    private static readonly (GuideTarget Target, KeyGesture Keys)[] Shortcuts =
    [
        (GuideTarget.Save, new(Key.Enter, KeyModifiers.Control)),
        (GuideTarget.Save, new(Key.S, KeyModifiers.Control)),
        (GuideTarget.Cancel, new(Key.Escape)),
        (GuideTarget.Bold, new(Key.B, KeyModifiers.Control)),
        (GuideTarget.Image, new(Key.I, ControlShift)),
        (GuideTarget.Symbols, new(Key.M, KeyModifiers.Control)),
        (GuideTarget.Graph, new(Key.G, KeyModifiers.Control)),
        (GuideTarget.Constants, new(Key.C, ControlShift)),
        (GuideTarget.Molecule, new(Key.M, ControlShift)),
        (GuideTarget.Reveal, new(Key.Space)),
        (GuideTarget.Reveal, new(Key.C)),
        (GuideTarget.Answer, new(Key.D1)),
        (GuideTarget.Answer, new(Key.NumPad1)),
        (GuideTarget.Answer, new(Key.D2)),
        (GuideTarget.Answer, new(Key.NumPad2)),
        (GuideTarget.Undo, new(Key.U)),
    ];

    private static readonly Key[] Editing =
        [Key.A, Key.C, Key.V, Key.X, Key.Z, Key.Y, Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.Back, Key.Delete];

    private static readonly Key[] OnAButton = [Key.Enter, Key.Space, Key.Left, Key.Right, Key.Up, Key.Down];

    /// <param name="inUse">What the guide lets be used now.</param>
    public static bool GoThrough(Key key, PhysicalKey place, KeyModifiers modifiers, KeyboardPlace keyboard, IEnumerable<GuideTarget> inUse)
    {
        // On a French keyboard the key marked 1 types "&".
        var meant = place switch
        {
            PhysicalKey.Digit1 when modifiers == KeyModifiers.None => Key.D1,
            PhysicalKey.Digit2 when modifiers == KeyModifiers.None => Key.D2,
            _ => key,
        };

        // The way around, and to the guide's box, is always open. So are the
        // system's own keys, and the signs that are typed with Alt Gr.
        if (key is Key.Tab or Key.F1 || modifiers.HasFlag(KeyModifiers.Alt) || modifiers.HasFlag(KeyModifiers.Meta))
            return true;

        if (inUse.Any(target => Shortcuts.Contains(
                (target, new KeyGesture(meant, modifiers)))))
            return true;

        return keyboard switch
        {
            KeyboardPlace.Box => modifiers == KeyModifiers.None && OnAButton.Contains(key),
            KeyboardPlace.InUse when modifiers.HasFlag(KeyModifiers.Control) => Editing.Contains(key) && !IsAShortcut(key, modifiers),
            KeyboardPlace.InUse => key != Key.Escape,
            _ => false,
        };
    }

    private static bool IsAShortcut(Key key, KeyModifiers modifiers) =>
        Shortcuts.Any(shortcut => shortcut.Keys.Equals(new KeyGesture(key, modifiers)));
}
