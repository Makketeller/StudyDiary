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
    /// <summary>On a button, in the guide's box or among what it lets be used.</summary>
    Button,

    /// <summary>In a box of text that may be written in.</summary>
    Text,

    /// <summary>On something that is held back.</summary>
    Held,
}

/// <summary>
/// Which keys go through while a guide holds the diary. A shortcut does the
/// same as a button, so it works when its button does.
/// </summary>
internal static class GuideKeys
{
    private const KeyModifiers CtrlShift = KeyModifiers.Control | KeyModifiers.Shift;

    private static readonly (GuideTarget Target, KeyGesture Keys)[] Shortcuts =
    [
        (GuideTarget.NewEntry, DiaryKeys.NewEntry),
        (GuideTarget.QuickCapture, DiaryKeys.QuickCapture),
        (GuideTarget.Review, DiaryKeys.Review),
        (GuideTarget.FreePractice, DiaryKeys.Practice),
        (GuideTarget.AddPaper, DiaryKeys.AddPaper),
        (GuideTarget.LogWrite, DiaryKeys.WriteInLog),
        (GuideTarget.Edit, DiaryKeys.Edit),
        (GuideTarget.Diary, new(Key.D1, KeyModifiers.Control)),
        (GuideTarget.DailyLog, new(Key.D2, KeyModifiers.Control)),
        (GuideTarget.Papers, new(Key.D3, KeyModifiers.Control)),
        (GuideTarget.LookBack, new(Key.D4, KeyModifiers.Control)),
        (GuideTarget.Search, new(Key.D5, KeyModifiers.Control)),
        (GuideTarget.YourData, new(Key.D6, KeyModifiers.Control)),
        (GuideTarget.LeaveReader, new(Key.W, KeyModifiers.Control)),
        (GuideTarget.Save, new(Key.Enter, KeyModifiers.Control)),
        (GuideTarget.Save, new(Key.S, KeyModifiers.Control)),
        (GuideTarget.Cancel, new(Key.Escape)),
        (GuideTarget.Bold, new(Key.B, KeyModifiers.Control)),
        (GuideTarget.Image, new(Key.I, CtrlShift)),
        (GuideTarget.Symbols, new(Key.M, KeyModifiers.Control)),
        (GuideTarget.Graph, new(Key.G, KeyModifiers.Control)),
        (GuideTarget.Constants, new(Key.C, CtrlShift)),
        (GuideTarget.Molecule, new(Key.M, CtrlShift)),
        (GuideTarget.Reveal, new(Key.Space)),
        (GuideTarget.Reveal, new(Key.C)),
        (GuideTarget.Answer, new(Key.D1)),
        (GuideTarget.Answer, new(Key.D2)),
        (GuideTarget.Undo, new(Key.U)),
    ];

    private static readonly Key[] Choosing = [Key.Left, Key.Right, Key.Up, Key.Down];

    // With Ctrl, in a box of text.
    private static readonly Key[] Editing =
        [Key.A, Key.C, Key.V, Key.X, Key.Z, Key.Y, Key.Home, Key.End, Key.Back, Key.Delete, .. Choosing];

    /// <param name="mark">The key by its place, for one that types something else on another keyboard.</param>
    /// <param name="inUse">What the guide lets be used now.</param>
    public static bool GoThrough(
        Key key, PhysicalKey mark, KeyModifiers modifiers, KeyboardPlace place, IEnumerable<GuideTarget> inUse)
    {
        var pressed = new KeyGesture(Figure(key, mark), modifiers);
        if (inUse.Any(target => Shortcuts.Contains((target, pressed))))
            return true;

        // It leads out of the entry, and is no letter.
        if (pressed == DiaryKeys.Back)
            return false;

        // The way around and to the guide's box, and the arrows, which only
        // choose. Then the system's own keys, and the signs typed with Alt Gr.
        if (key is Key.Tab or Key.F1 || (modifiers == KeyModifiers.None && Choosing.Contains(key))
            || modifiers.HasFlag(KeyModifiers.Alt) || modifiers.HasFlag(KeyModifiers.Meta))
            return true;

        return place switch
        {
            KeyboardPlace.Button => modifiers == KeyModifiers.None && key is Key.Enter or Key.Space,
            KeyboardPlace.Text when modifiers.HasFlag(KeyModifiers.Control) =>
                Editing.Contains(key) && !Shortcuts.Any(shortcut => shortcut.Keys == pressed),
            KeyboardPlace.Text => key != Key.Escape,
            _ => false,
        };
    }

    // The keys the app hears as 1 to 6, whichever they are here.
    private static Key Figure(Key key, PhysicalKey mark) =>
        mark is >= PhysicalKey.Digit1 and <= PhysicalKey.Digit6 ? Key.D1 + (mark - PhysicalKey.Digit1)
        : key is >= Key.NumPad1 and <= Key.NumPad6 ? Key.D1 + (key - Key.NumPad1)
        : key;
}
