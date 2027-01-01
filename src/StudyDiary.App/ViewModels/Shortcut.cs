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
            new("Arrow keys", "Choose: a row, a button, or sideways the menu, the list and the page"),
            new("Enter", "Take what is chosen"),
            new("Esc", "Back"),
            new("F1", "Help, or to the guide's box while one is open"),
        ]),
        new("Anywhere in the diary",
        [
            new("Ctrl+N", "New entry"),
            new("Ctrl+Shift+N", "Write in today's log"),
            new("Ctrl+Shift+Q", "Quick capture"),
            new("Ctrl+O", "Add a paper or PDF"),
            new("Ctrl+R", "Review"),
            new("Ctrl+P", "Free practice"),
            new("Ctrl+1", "Diary"),
            new("Ctrl+2", "Daily log"),
            new("Ctrl+3", "Papers"),
            new("Ctrl+4", "Look back"),
            new("Ctrl+5", "Search"),
            new("Ctrl+6", "Your data"),
            new("Ctrl+,", "Settings"),
            new("Ctrl+F", "Find"),
        ]),
        new("Entries",
        [
            new("Down", "From the search box into the list"),
            new("Ctrl+E", "Edit the entry"),
            new("Ctrl+T", "Its tags"),
            new("Ctrl+Shift+S", "Add its source"),
            new("Del", "Delete the entry, once you say yes"),
            new("Ctrl+Shift+F", "Filter by tags and dates"),
            new("Ctrl+Shift+R", "Review only what the filter shows"),
            new("Left and Right", "Between the links in an entry"),
            new("Alt+Left", "Back to Look back, when you came from there"),
            new("Ctrl++", "Larger text"),
            new("Ctrl+-", "Smaller text"),
            new("Ctrl+0", "Text at 100%"),
            new("Ctrl+mouse wheel", "Larger or smaller text, wherever you read or write an entry"),
        ]),
        new("Reviewing and practising",
        [
            new("Space", "Reveal the answer, or keep going"),
            new("1", "Pass"),
            new("2", "Fail"),
            new("Left or Right", "To Pass and Fail, once the answer shows"),
            new("U", "Undo the last answer"),
            new("C", "Lift one cover off a figure"),
            new("L", "Your log from that day"),
            new("T", "The entry's tags, once the answer shows"),
            new("Ctrl++", "Larger text. Ctrl+- is smaller, and Ctrl+0 is 100%"),
            new("Esc", "Done for now"),
        ]),
        new("Writing",
        [
            new("Ctrl+Enter", "Save. Ctrl+S does the same"),
            new("Esc", "Cancel"),
            new("Ctrl+B", "Bold"),
            new("Ctrl+I", "Italic"),
            new("Ctrl+H", "Heading"),
            new("Ctrl+L", "Bulleted list"),
            new("Ctrl+Shift+L", "Numbered list"),
            new("Ctrl+K", "Link"),
            new("Ctrl+E", "Code"),
            new("Ctrl+Shift+I", "Image"),
            new("Ctrl+Shift+S", "Take a screenshot"),
            new("Ctrl+M", "Symbols"),
            new("Ctrl+G", "Graph"),
            new("Ctrl+Shift+C", "Constants"),
            new("Ctrl+Shift+M", "Molecule"),
            new("Ctrl++", "All three texts larger. Ctrl+- is smaller, and Ctrl+0 is 100%"),
            new("Alt++", "Only the text you write in larger. Alt+- is smaller, and Alt+0 is 100%"),
        ]),
        new("Graphs, molecules and hidden parts",
        [
            new("Enter", "Done"),
            new("Arrow keys", "Turn a 3D surface, go between atoms and bonds, or move a box over a figure"),
            new("N", "A new box over a figure"),
            new("Shift+arrows", "Make the box larger or smaller"),
            new("Space", "The next box"),
            new("Ctrl+Z", "Undo, for molecules and hidden parts"),
            new("Del", "Remove what is chosen"),
            new("Esc", "Cancel"),
        ]),
        new("Daily log and Look back",
        [
            new("Ctrl+Left", "An earlier day"),
            new("Ctrl+Right", "A later one"),
            new("Ctrl+D", "Another day in Look back"),
            new("Left and Right", "Along the stones in Look back, or turn the pages of your log"),
            new("Space", "The next pages of your log"),
            new("Home and End", "Its first and its newest page"),
        ]),
        new("Papers",
        [
            new("Enter", "Read the chosen paper"),
            new("Ctrl+E", "Edit it"),
            new("Del", "Delete it, once you say yes"),
            new("Ctrl+Shift+W", "Write an entry from it"),
            new("Ctrl+Shift+F", "Show only the entries from it"),
            new("Ctrl+Shift+O", "Open it in another program"),
            new("Ctrl+C", "Copy its BibTeX"),
        ]),
        new("Reading a paper",
        [
            new("Shift+Down", "Mark a paragraph or an equation, and then the next one. Shift+Up goes back"),
            new("N", "Mark a figure: arrow keys move the box, with Shift they size it"),
            new("Enter", "Put what is marked into a new entry"),
            new("Ctrl+F", "Find in the paper. Enter goes to the next place, Shift+Enter to the one before"),
            new("Ctrl+G", "Go to a page"),
            new("Alt+Left", "Back to where a link was"),
            new("F4", "The paper's contents"),
            new("Ctrl++", "Larger"),
            new("Ctrl+-", "Smaller"),
            new("Ctrl+0", "As wide as the window"),
            new("Ctrl+C", "Copy what is picked"),
            new("Ctrl+W", "Close the paper"),
        ]),
        new("Quick capture",
        [
            new("Ctrl+Enter", "Save"),
            new("Ctrl+Tab", "Between an entry and the daily log"),
            new("Ctrl+Shift+S", "Take a screenshot"),
            new("Esc", "Close, and keep the words for next time"),
        ]),
    ];
}
