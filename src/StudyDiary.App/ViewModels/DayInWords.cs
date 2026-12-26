// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A day's log as it stands on the card of memory lane: its words, and beside
/// them its picture when it has a single one.
/// </summary>
/// <param name="Picture">
/// The picture as it is written in the text, or null when there is none, or
/// when it belongs among the words.
/// </param>
/// <param name="IsOneLine">
/// Whether it is so little that it can stand in the middle in large letters.
/// </param>
internal sealed record DayInWords(ImmutableArray<LogPostText> Posts, string? Picture, bool IsOneLine)
{
    // About three lines of large letters.
    private const int LongestLine = 140;

    public static DayInWords Of(IReadOnlyCollection<DayLog> posts)
    {
        ImmutableArray<LogPostText> asWritten = [.. posts.Select(post => new LogPostText(post))];
        if (posts.Select(PictureOnItsOwn).OfType<ImagePlace>().ToList() is not [var only]
            || posts.Sum(post => MarkdownReader.ImagesIn(post.Body).Count()) > 1)
            return new(asWritten, null, IsShort(asWritten));

        var with = posts.First(post => PictureOnItsOwn(post) is not null);
        var words = (with.Body[..only.Open].TrimEnd() + "\n\n" + with.Body[only.End..].TrimStart()).Trim();
        ImmutableArray<LogPostText> beside =
        [
            .. posts.Select(post => post == with ? new LogPostText(post, words) : new LogPostText(post))
                .Where(post => post.Body.Length > 0),
        ];

        // A picture and nothing else has the card for itself.
        return beside.IsEmpty
            ? new(asWritten, null, IsOneLine: false)
            : new(beside, with.Body[only.Open..only.End], IsOneLine: false);
    }

    private static bool IsShort(ImmutableArray<LogPostText> posts) =>
        posts is [{ Body: var body }] && body.Length <= LongestLine && !body.Contains('\n') && MarkdownReader.Read(body) is [ProsePart];

    // Alone on its line. One in the middle of a sentence or in a list stays there.
    private static ImagePlace? PictureOnItsOwn(DayLog post) =>
        MarkdownReader.ImagesIn(post.Body)
            .Where(image => IsBlank(post.Body[..image.Open].Split('\n')[^1]) && IsBlank(post.Body[image.End..].Split('\n')[0]))
            .Select(image => (ImagePlace?)image)
            .FirstOrDefault();

    private static bool IsBlank(string text) => string.IsNullOrWhiteSpace(text);
}
