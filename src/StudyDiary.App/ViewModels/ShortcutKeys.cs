// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The keys of a shortcut that works in every program. A <c>record</c>, so two
/// with the same keys are equal.
/// </summary>
/// <param name="Key">
/// The one pressed last: "N", "5" or "F9". One set outside the app can be any
/// other, by the system's name for it.
/// </param>
public sealed record ShortcutKeys(
    string Key, bool Control = false, bool Alt = false, bool Shift = false, bool Super = false)
{
    /// <summary>What the app offers first. Neither GNOME nor Windows uses it.</summary>
    public static ShortcutKeys Suggested { get; } = new("N", Control: true, Alt: true);

    /// <summary>
    /// Whether the app may set them. They are taken from every other program,
    /// so nothing that is typed or that one key alone does can be among them.
    /// </summary>
    public bool CanBeSet => IsLetterDigitOrFunctionKey && (Super || Held >= 2);

    private int Held => (Control ? 1 : 0) + (Alt ? 1 : 0) + (Shift ? 1 : 0);

    private bool IsLetterDigitOrFunctionKey => Key switch
    {
        [>= 'A' and <= 'Z'] or [>= '0' and <= '9'] => true,
        ['F', .. var number] => int.TryParse(number, out var n) && n is >= 1 and <= 12,
        _ => false,
    };

    public override string ToString() => string.Join(" + ", Names());

    private IEnumerable<string> Names()
    {
        if (Super)
            yield return "Super";
        if (Control)
            yield return "Ctrl";
        if (Alt)
            yield return "Alt";
        if (Shift)
            yield return "Shift";
        yield return Key;
    }
}
