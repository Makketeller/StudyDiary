// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <param name="Keys">As they are written on a button.</param>
public sealed record Shortcut(string Keys, string Does);

/// <summary>
/// Every key of the app, by where it works, for the Help page. The views give
/// the keys their work, so a key that changes there changes here too.
/// </summary>
public sealed record ShortcutGroup(string Name, IReadOnlyList<Shortcut> Shortcuts)
{
    public static IReadOnlyList<ShortcutGroup> All { get; } =
    [
        new("Everywhere",
        [
            new("F1", "Help, or to the guide's box while one is open"),
        ]),
        new("Reviewing and practising",
        [
            new("Space", "Reveal the answer, or keep going"),
            new("1", "Pass"),
            new("2", "Fail"),
            new("U", "Undo the last answer"),
            new("C", "Lift one cover off a figure"),
            new("L", "Your log from that day"),
            new("Esc", "Done for now"),
        ]),
        new("Writing",
        [
            new("Ctrl+B", "Bold"),
            new("Ctrl+I", "Italic"),
            new("Ctrl+H", "Heading"),
            new("Ctrl+L", "Bulleted list"),
            new("Ctrl+Shift+L", "Numbered list"),
            new("Ctrl+K", "Link"),
            new("Ctrl+E", "Code"),
            new("Ctrl+Shift+I", "Image"),
            new("Ctrl+M", "Symbols"),
            new("Ctrl+G", "Graph"),
            new("Ctrl+Shift+C", "Constants"),
            new("Ctrl+Shift+M", "Molecule"),
        ]),
        new("Graphs, molecules and hidden parts",
        [
            new("Enter", "Done"),
            new("Ctrl+Z", "Undo, for molecules and hidden parts"),
            new("Del", "Remove what is chosen"),
            new("Esc", "Cancel"),
        ]),
        new("Reading a paper",
        [
            new("Ctrl+F", "Find in the paper"),
            new("Enter", "The next place it was found"),
            new("Shift+Enter", "The one before"),
            new("Ctrl+G", "Go to a page"),
            new("Alt+Left", "Back to where a link was"),
            new("F4", "The paper's contents"),
            new("Ctrl++", "Larger"),
            new("Ctrl+-", "Smaller"),
            new("Ctrl+0", "As wide as the window"),
            new("Ctrl+C", "Copy what is picked"),
        ]),
        new("Quick capture",
        [
            new("Ctrl+Enter", "Save"),
            new("Ctrl+Tab", "Between an entry and the daily log"),
            new("Esc", "Close, and keep the words for next time"),
        ]),
    ];
}
