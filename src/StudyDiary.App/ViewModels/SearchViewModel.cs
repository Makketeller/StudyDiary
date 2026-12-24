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

/// <summary>
/// One search over the entries, the papers and the daily log (DESIGN §4).
/// Beside the entries, like the papers, and it keeps its words while someone
/// looks at what it found.
/// </summary>
public sealed class SearchViewModel : ViewModelBase
{
    private const int FewRows = 6;
    private const int MoreRows = 40;
    private const int FewPages = 3;
    private const int MostNamed = 5;

    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly DailyLogViewModel _log;
    private readonly PapersViewModel _papers;
    private readonly PaperTexts _texts;
    private readonly SearchActions _actions;

    private Task<Written> _written = Task.FromResult(new Written([], []));
    private string _words = "";
    private SearchKind _kind;
    private DiarySearch? _found;
    private ImmutableArray<SearchSection> _sections = [];
    private CancellationTokenSource? _searching;

    // How much of a long list is shown, by its kind, and the papers with all
    // their pages shown.
    private readonly Dictionary<SearchKind, int> _shown = [];
    private readonly HashSet<Guid> _unfolded = [];

    private sealed record Written(ImmutableArray<SearchedEntry> Entries, ImmutableArray<SearchedPost> Posts);

    /// <param name="entries">The diary's own collection, as it changes.</param>
    internal SearchViewModel(
        IReadOnlyCollection<Entry> entries, DailyLogViewModel log, PapersViewModel papers,
        PaperTexts texts, SearchActions actions)
    {
        _entries = entries;
        _log = log;
        _papers = papers;
        _texts = texts;
        _actions = actions;
        Kinds =
        [
            new(SearchKind.Everything, "Everything", Choose),
            new(SearchKind.Entries, "Entries", Choose),
            new(SearchKind.Papers, "Papers", Choose),
            new(SearchKind.DailyLog, "Daily log", Choose),
        ];
    }

    // What to look for

    /// <summary>The words to look for, as typed (<see cref="SearchWords"/>).</summary>
    public string Words
    {
        get => _words;
        set
        {
            if (!SetField(ref _words, value ?? ""))
                return;

            _shown.Clear();
            _unfolded.Clear();
            Search();
        }
    }

    public ImmutableArray<SearchKindChoice> Kinds { get; }

    private void Choose(SearchKind kind)
    {
        _kind = kind;
        _shown.Clear();
        foreach (var choice in Kinds)
            choice.IsChosen = choice.Kind == kind;
        ShowWhatWasFound();
    }

    // Coming and going

    /// <summary>
    /// Asks the view to put the keyboard in the box. The first time there is
    /// no view yet, which does it by itself when it is made.
    /// </summary>
    internal event Action? Opened;

    // Called when the search is shown, so it only awaits (ARCHITECTURE).
    internal async void Open() => await OpenAsync();

    internal async Task OpenAsync()
    {
        Opened?.Invoke();
        _texts.ForgetProblems();
        await Task.WhenAll(TakeInWhatIsWrittenAsync(), PrepareAsync());
    }

    // Called when an entry changed behind a review, a paper or "Your data", so
    // it only awaits (ARCHITECTURE).
    internal async void NoticeChangedEntries() => await TakeInWhatIsWrittenAsync();

    // Searches again too, and not only when more is typed.
    private Task TakeInWhatIsWrittenAsync()
    {
        // Copied here and read on another thread, where an entry that is
        // changed meanwhile cannot be met half done.
        var entries = _entries
            .Select(entry => (Entry: entry, entry.CreatedAt, entry.Title, entry.Body, entry.Tags)).ToList();
        var posts = _log.All.Select(post => (Post: post, post.CreatedAt, post.Body)).ToList();
        _written = Task.Run(() => new Written(
            [.. entries.Select(entry => new SearchedEntry(
                entry.Entry, entry.CreatedAt,
                new(MarkdownReader.AllWords(entry.Title)), new(MarkdownReader.AllWords(entry.Body)),
                [.. entry.Tags.Select(tag => tag.Name)]))],
            [.. posts.Select(post => new SearchedPost(
                post.Post, post.CreatedAt, new(MarkdownReader.AllWords(post.Body))))]));
        return SearchAsync();
    }

    // Called when a paper was added, so it only awaits (ARCHITECTURE). Its
    // text is taken out at once, and then there is nothing to wait for later.
    internal async void NoticeChangedPapers() => await PrepareAsync();

    private async Task PrepareAsync()
    {
        await _texts.PrepareAsync(() => _papers.All, changed: () =>
        {
            OnPropertyChanged(nameof(ProgressText));
            Search();
        });
        OnPropertyChanged(nameof(UnreadText));
    }

    // Searching

    // Entered from typing, so it only awaits (ARCHITECTURE).
    private async void Search() => await SearchAsync();

    /// <summary>
    /// Goes through everything on another thread. What was found before stays
    /// until then, so the page does not blink at every letter.
    /// </summary>
    internal async Task SearchAsync()
    {
        _searching?.Cancel();
        var words = SearchWords.Read(Words);
        if (words.IsEmpty)
        {
            _found = null;
            ShowWhatWasFound();
            return;
        }

        var searching = _searching = new CancellationTokenSource();
        var written = _written;
        var papers = _papers.All.Select(paper => (Paper: paper, paper.Title, Pages: _texts.PagesOf(paper))).ToList();
        try
        {
            var found = await Task.Run(async () =>
            {
                var (entries, posts) = await written;
                return DiarySearch.Find(
                    words, entries,
                    papers.Select(paper => new SearchedPaper(
                        paper.Paper, new(MarkdownReader.AllWords(paper.Title)),
                        new(PaperText.Full(paper.Paper.Reference)), paper.Pages)),
                    posts, searching.Token);
            }, searching.Token);
            searching.Token.ThrowIfCancellationRequested();

            _found = found;
            ShowWhatWasFound();
        }
        catch (OperationCanceledException)
        {
            // Other words are looked for by now.
        }
    }

    // What it found

    /// <summary>One for each part of the diary with something in it.</summary>
    public ImmutableArray<SearchSection> Sections
    {
        get => _sections;
        private set
        {
            _sections = value;
            OnPropertyChanged(nameof(Sections));
            OnPropertyChanged(nameof(EmptyText));
            OnPropertyChanged(nameof(ShowsHints));
        }
    }

    /// <summary>What the page says while it shows nothing found, or null.</summary>
    public string? EmptyText =>
        !Sections.IsEmpty ? null
        : _found is null
            ? "Finds words in your entries, in your daily log and inside your papers."
        : _kind != SearchKind.Everything && _found.HasFound ? "Nothing here. There is something under Everything."
        : "Nothing found.";

    /// <summary>
    /// Whether the page says what can be typed: before a search, and when one
    /// found nothing, since that is when it helps.
    /// </summary>
    public bool ShowsHints => _found is not { HasFound: true };

    /// <summary>Said while papers are gone through for the first time, or null.</summary>
    public string? ProgressText => _texts.Progress is { } progress
        ? $"Reading your papers so they can be searched, {progress.Done + 1} of {progress.Of}. Each is read only once."
        : null;

    /// <summary>The papers that cannot be searched inside, and why, or null.</summary>
    public string? UnreadText
    {
        get
        {
            var unread = _papers.All.Where(paper => _texts.ProblemWith(paper) is not null).ToList();
            if (unread.Count == 0)
                return null;

            var names = unread.Take(MostNamed).Select(
                paper => $"{MarkdownReader.PlainFirstLine(paper.ShortName)} ({_texts.ProblemWith(paper)})");
            return $"Not searched inside: {string.Join(", ", names)}"
                + (unread.Count > MostNamed ? $" and {unread.Count - MostNamed} more." : ".");
        }
    }

    private void ShowWhatWasFound()
    {
        if (_found is null)
        {
            Sections = [];
            return;
        }

        SearchSection?[] sections =
        [
            Section(SearchKind.Entries, "Entries", _found.Entries, found => [RowOf(found)]),
            Section(SearchKind.Papers, "Papers", _found.Papers, RowsOf),
            Section(SearchKind.DailyLog, "Daily log", _found.Posts, found => [RowOf(found)]),
        ];
        Sections = [.. sections.OfType<SearchSection>()];
    }

    private SearchSection? Section<T>(
        SearchKind kind, string heading, ImmutableArray<T> found, Func<T, IEnumerable<SearchRow>> rows)
    {
        if (found.IsEmpty || (_kind != SearchKind.Everything && _kind != kind))
            return null;

        var shown = _shown.GetValueOrDefault(kind, _kind == kind ? MoreRows : FewRows);
        return new(heading, [.. found.Take(shown).SelectMany(rows)], found.Length - shown, showMore: () =>
        {
            _shown[kind] = shown + MoreRows;
            ShowWhatWasFound();
        });
    }

    private SearchRow RowOf(FoundEntry found)
    {
        var (entry, match) = found;
        var hasTitle = entry.Title.Text.Length > 0;
        return new(
            hasTitle
                ? SearchSnippet.Whole(entry.Title, match.Places[0])
                : SearchSnippet.Whole(new(MarkdownReader.FirstLine(entry.Entry.Body)), []),
            TimeText.ShortDay(entry.Entry.CreatedOn),
            SearchSnippet.Around(entry.Body, match.Places[1]),
            open: () =>
            {
                _actions.OpenEntry(entry.Entry);
                return Task.CompletedTask;
            });
    }

    private SearchRow RowOf(FoundPost found) => new(
        [new(TimeText.Day(found.In.Post.CreatedOn), IsFound: false)],
        TimeText.TimeOfDay(found.In.Post.CreatedAt),
        SearchSnippet.Around(found.In.Body, found.Match.Places[0]),
        open: () =>
        {
            _actions.OpenDay(found.In.Post.CreatedOn);
            return Task.CompletedTask;
        });

    private IEnumerable<SearchRow> RowsOf(FoundPaper found)
    {
        var paper = found.In;
        if (found.Itself is { } itself)
            yield return new(
                SearchSnippet.Whole(paper.Title, itself.Places[0]), "",
                SearchSnippet.Whole(paper.About, itself.Places[1]),
                open: () =>
                {
                    _actions.OpenPaper(paper.Paper);
                    return Task.CompletedTask;
                });

        var shown = _unfolded.Contains(paper.Paper.Id) ? found.Pages.Length : Math.Min(FewPages, found.Pages.Length);
        var hidden = found.Pages.Length - shown;
        for (var i = 0; i < shown; i++)
        {
            var page = found.Pages[i];
            var isLast = i == shown - 1 && hidden > 0;
            yield return new(
                SearchSnippet.Whole(paper.Title, page.Match.Places[1]), $"p. {page.Number}",
                SearchSnippet.Around(page.Text, page.Match.Places[0]),
                open: () => _actions.ReadAsync(paper.Paper, page.Number, WordsToLight(page)),
                moreText: !isLast ? null : hidden == 1 ? "1 more page in this paper" : $"{hidden} more pages in this paper",
                showMore: () =>
                {
                    _unfolded.Add(paper.Paper.Id);
                    ShowWhatWasFound();
                });
        }
    }

    // As they are on the page, since the reader forgives no spelling.
    private static string WordsToLight(FoundPage page)
    {
        var range = page.Match.Places[0][0].Range;
        return page.Text.Text[range.Start..range.End];
    }
}
