// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Tags as one line of text, the way they are typed: separated by spaces
/// or commas, with or without the '#' (DESIGN §10).
/// </summary>
internal static class TagText
{
    /// <summary>The tags in the text. Any text will do: none is refused.</summary>
    public static Tag[] Read(string text) =>
        text.Replace(',', ' ')
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) // null: any white space
            .Select(word => word.TrimStart('#'))
            .Where(name => name != "")
            .Select(name => new Tag(name))
            .Distinct()
            .ToArray();

    /// <summary>As the diary shows them, such as "#lab #solid-state".</summary>
    public static string Show(IEnumerable<Tag> tags) =>
        string.Join(' ', tags.Select(tag => $"#{tag.Name}"));

    public static string Write(IEnumerable<Tag> tags) =>
        string.Join(' ', tags.Select(tag => tag.Name));
}
