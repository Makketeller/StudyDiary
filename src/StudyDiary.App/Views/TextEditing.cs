// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Changes the text in a text box as if it were typed.</summary>
internal static class TextEditing
{
    // Only the part that differs is typed over, as one step, so Ctrl+Z takes
    // back exactly what the button did.
    public static void Apply(TextBox box, Func<SelectedText, SelectedText> format)
    {
        var from = TextIn(box);
        var old = from.Text;
        var made = format(from);

        var shorter = Math.Min(old.Length, made.Text.Length);
        var before = 0;
        while (before < shorter && old[before] == made.Text[before])
            before++;
        var after = 0;
        while (after < shorter - before && old[^(after + 1)] == made.Text[^(after + 1)])
            after++;

        // Two images can begin or end alike, and a selection takes in the whole
        // of one or nothing.
        var images = MarkdownReader.ImagesIn(old).ToList();
        before = ImagePlace.Outside(images, before, from: old.Length);
        after = old.Length - ImagePlace.Outside(images, old.Length - after, from: 0);

        box.Focus();
        box.SelectionStart = before;
        box.SelectionEnd = old.Length - after;
        box.SelectedText = made.Text[before..(made.Text.Length - after)];
        // The cursor at the start and the selection drawn from there, as when it
        // is made by hand. Anywhere else, the End and Home keys go wrong after it.
        box.CaretIndex = made.Start;
        box.SelectionEnd = made.End;
    }

    // A selection made backwards has its start after its end.
    public static SelectedText TextIn(TextBox box) => new(
        box.Text ?? "",
        Math.Min(box.SelectionStart, box.SelectionEnd),
        Math.Max(box.SelectionStart, box.SelectionEnd));
}
