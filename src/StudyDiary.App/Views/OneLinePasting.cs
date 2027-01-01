// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace StudyDiary.App.Views;

/// <summary>
/// Pasting several lines into a text box that holds one, such as the tags.
/// Avalonia keeps the first line and drops the rest without a word. Where that
/// first line is empty, as when a line is copied with the line break before it,
/// nothing is pasted at all.
/// </summary>
internal static class OneLinePasting
{
    // What Avalonia takes for the end of a line. Word writes \v for Shift+Enter.
    private static readonly char[] LineBreaks = ['\n', '\r', '\v', '\f', '\u0085', '\u2028', '\u2029'];

    // Only ever touched on the UI thread.
    private static bool _isPastingAsItIs;

    /// <summary>For every text box in the app, as <see cref="Tooltips"/> does.</summary>
    public static void KeepEveryLine() =>
        TextBox.PastingFromClipboardEvent.AddClassHandler<TextBox>(Paste);

    /// <summary>The lines after one another, with a space between them. Empty ones are left out.</summary>
    public static string InOneLine(string text) =>
        text.IndexOfAny(LineBreaks) < 0
            ? text
            : string.Join(' ', text.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    // Stopped, looked at and asked for again, as in ImagePasting. An event
    // handler, so it may be async void (ARCHITECTURE).
    private static async void Paste(TextBox box, RoutedEventArgs e)
    {
        if (_isPastingAsItIs || box.AcceptsReturn || TopLevel.GetTopLevel(box)?.Clipboard is not { } clipboard)
            return;

        e.Handled = true;

        string? text;
        try
        {
            text = await clipboard.TryGetTextAsync();
        }
        catch (Exception problem) when (problem is TimeoutException or UnauthorizedAccessException)
        {
            // Another program holds the clipboard. The text box says nothing then either.
            return;
        }

        if (string.IsNullOrEmpty(text))
            return;

        var line = InOneLine(text);
        if (line == text)
            PasteAsItIs(box);
        else if (line != "") // which would delete what is selected
            box.SelectedText = line;
    }

    private static void PasteAsItIs(TextBox box)
    {
        _isPastingAsItIs = true;
        try
        {
            box.Paste();
        }
        finally
        {
            _isPastingAsItIs = false;
        }
    }
}
