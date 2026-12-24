// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>What was found in one part of the diary.</summary>
public sealed class SearchSection
{
    private readonly Action _showMore;

    internal SearchSection(string heading, ImmutableArray<SearchRow> rows, int hidden, Action showMore)
    {
        Heading = heading;
        Rows = rows;
        MoreText = hidden > 0 ? $"{hidden} more" : null;
        _showMore = showMore;
    }

    public string Heading { get; }

    public ImmutableArray<SearchRow> Rows { get; }

    /// <summary>Such as "12 more", or null when all of it is shown.</summary>
    public string? MoreText { get; }

    public void ShowMore() => _showMore();
}

/// <summary>One thing found: what it is in, and the words in their sentence.</summary>
public sealed class SearchRow
{
    private readonly Func<Task> _open;
    private readonly Action? _showMore;

    internal SearchRow(
        ImmutableArray<SnippetPiece> title, string where, ImmutableArray<SnippetPiece> snippet, Func<Task> open,
        string? moreText = null, Action? showMore = null)
    {
        Title = title;
        Where = where;
        Snippet = snippet;
        MoreText = moreText;
        _open = open;
        _showMore = showMore;
    }

    public ImmutableArray<SnippetPiece> Title { get; }

    /// <summary>Such as "p. 3", or the day. May be empty.</summary>
    public string Where { get; }

    public ImmutableArray<SnippetPiece> Snippet { get; }

    public bool HasSnippet => !Snippet.IsEmpty;

    /// <summary>Such as "9 more pages", under the last one shown of a paper, or null.</summary>
    public string? MoreText { get; }

    // Bound to the row: it only awaits (ARCHITECTURE).
    public async void Open() => await OpenAsync();

    public Task OpenAsync() => _open();

    public void ShowMore() => _showMore?.Invoke();
}
