// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>An entry as it was when the search was opened, ready to be searched.</summary>
internal sealed record SearchedEntry(
    Entry Entry, DateTimeOffset At, SearchedText Title, SearchedText Body, ImmutableArray<string> Tags);

/// <summary>A post of the daily log, likewise.</summary>
internal sealed record SearchedPost(DayLog Post, DateTimeOffset At, SearchedText Body);

/// <param name="About">Its authors, where it was published and when.</param>
/// <param name="Pages">The text inside its PDF. Empty while that is not to be had.</param>
internal sealed record SearchedPaper(
    Paper Paper, SearchedText Title, SearchedText About, ImmutableArray<SearchedText> Pages);

internal sealed record FoundEntry(SearchedEntry In, SearchMatch Match);

internal sealed record FoundPost(SearchedPost In, SearchMatch Match);

/// <param name="Itself">The words in its title and details, or null.</param>
/// <param name="Pages">The pages with the words, the first one first.</param>
internal sealed record FoundPaper(SearchedPaper In, SearchMatch? Itself, ImmutableArray<FoundPage> Pages)
{
    public Nearness Nearness => Itself?.Nearness ?? Pages[0].Match.Nearness;
}

/// <param name="Number">From 1.</param>
internal sealed record FoundPage(int Number, SearchedText Text, SearchMatch Match);

/// <summary>
/// One search over everything (DESIGN §4): what matches best comes first, and
/// then what is newest. It reads every text each time. That is fast enough for
/// hundreds of papers (ARCHITECTURE), and there is no index to go out of date.
/// </summary>
internal sealed record DiarySearch(
    ImmutableArray<FoundEntry> Entries, ImmutableArray<FoundPaper> Papers, ImmutableArray<FoundPost> Posts)
{
    public bool HasFound => !(Entries.IsEmpty && Papers.IsEmpty && Posts.IsEmpty);

    /// <param name="papers">The latest added first, the order they stay in.</param>
    public static DiarySearch Find(
        SearchWords words, IEnumerable<SearchedEntry> entries, IEnumerable<SearchedPaper> papers,
        IEnumerable<SearchedPost> posts, CancellationToken cancel = default)
    {
        var (allEntries, allPapers, allPosts) = (entries.ToList(), papers.ToList(), posts.ToList());
        var found = FindOnce(words, allEntries, allPapers, allPosts, cancel);
        return found.HasFound ? found : FindOnce(words.AsUnfinished(), allEntries, allPapers, allPosts, cancel);
    }

    private static DiarySearch FindOnce(
        SearchWords words, IEnumerable<SearchedEntry> entries, IEnumerable<SearchedPaper> papers,
        IEnumerable<SearchedPost> posts, CancellationToken cancel)
    {
        return new(
            [.. Found(entries, entry => words.Find([entry.Title, entry.Body], entry.Tags) is { } match
                    ? new FoundEntry(entry, match) : null)
                .OrderBy(found => found.Match.Nearness).ThenByDescending(found => found.In.At)],
            [.. Found(papers, paper => In(paper, words, cancel)).OrderBy(found => found.Nearness)],
            [.. Found(posts, post => words.Find([post.Body]) is { } match ? new FoundPost(post, match) : null)
                .OrderBy(found => found.Match.Nearness).ThenByDescending(found => found.In.At)]);

        IEnumerable<TFound> Found<T, TFound>(IEnumerable<T> all, Func<T, TFound?> find) where TFound : class
        {
            foreach (var one in all)
            {
                cancel.ThrowIfCancellationRequested();
                if (find(one) is { } found)
                    yield return found;
            }
        }
    }

    // The author may be one of the words and the rest be on a page, as in
    // "berg edge", but a page needs at least one of its own.
    private static FoundPaper? In(SearchedPaper paper, SearchWords words, CancellationToken cancel)
    {
        var itself = words.Find([paper.Title, paper.About]);
        var pages = new List<FoundPage>();
        for (var i = 0; i < paper.Pages.Length; i++)
        {
            cancel.ThrowIfCancellationRequested();
            if (words.Find([paper.Pages[i], paper.Title, paper.About]) is { } match && !match.Places[0].IsEmpty)
                pages.Add(new(i + 1, paper.Pages[i], match));
        }

        if (itself is null && pages.Count == 0)
            return null;

        // Beside pages with the word itself, those with one like it are noise.
        var nearest = pages.Select(page => page.Match.Nearness).Append(itself?.Nearness ?? pages[0].Match.Nearness).Min();
        return new(
            paper,
            itself?.Nearness == nearest ? itself : null,
            [.. pages.Where(page => page.Match.Nearness == nearest)]);
    }
}
