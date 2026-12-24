// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Globalization;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// "Look back" (DESIGN §5): an old day with everything written on it, the ways
/// to the days around it, and a few entries that are still known. It reports
/// what happened and grades nothing. Beside the entries, like the daily log.
/// </summary>
public sealed class LookBackViewModel : ViewModelBase
{
    private const int FewEntries = 3;

    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly LeitnerLadder _ladder;
    private readonly Random _random;
    private readonly IShownDays _shownDays;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly DailyLogViewModel _log;
    private readonly Action<Entry> _openEntry;
    private readonly Dictionary<DateOnly, DateOnly> _shown;

    private DateOnly _today;
    private DateOnly? _day;
    private DateOnly? _pickedOn;
    private int _reviews;

    /// <param name="entries">The diary's own collection, as it changes.</param>
    /// <param name="openEntry">Shows an entry in the diary.</param>
    internal LookBackViewModel(
        IEntryStore store,
        TimeProvider clock,
        LeitnerLadder ladder,
        Random random,
        IShownDays shownDays,
        IReadOnlyCollection<Entry> entries,
        DailyLogViewModel log,
        Action<Entry> openEntry)
    {
        _store = store;
        _clock = clock;
        _ladder = ladder;
        _random = random;
        _shownDays = shownDays;
        _entries = entries;
        _log = log;
        _openEntry = openEntry;
        _shown = new Dictionary<DateOnly, DateOnly>(shownDays.All);
        _today = Today();
    }

    /// <summary>Where the images in the entries and the posts are.</summary>
    public IAttachments Attachments => _store.Attachments;

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    // Coming to the page

    // Called when the page is shown, so it only awaits (ARCHITECTURE).
    internal async void Open() => await OpenAsync();

    /// <summary>
    /// Opens on a day that was not shown lately, or on the page as it was left
    /// earlier today: someone may only have gone to look at an entry.
    /// </summary>
    internal async Task OpenAsync()
    {
        _today = Today();
        if (_pickedOn == _today && StillHasItsDay())
        {
            ReadPostsAgain();
            await NoticeAnswersAsync();
            return;
        }

        _pickedOn = _today;
        var day = Days().ToOpenOn(_random);
        StillWithYou = PickStillKnown(except: day);
        var remembering = ShowAsync(day);

        await CountReviewsAsync();
        await remembering;
    }

    // What was written on it may have been deleted meanwhile.
    private bool StillHasItsDay() =>
        _day is { } day && (_log.PostsOf(day).Count > 0 || EntriesOf(day).Any());

    // A post may have been changed on the log's page. Announced only then, as
    // in NoticeChangedEntries.
    private void ReadPostsAgain()
    {
        var posts = PostsOfTheDay();
        if (posts.Select(post => (post.Time, post.Body)).SequenceEqual(Posts.Select(post => (post.Time, post.Body))))
            return;

        Posts = posts;
        OnPropertyChanged(nameof(Posts));
        OnPropertyChanged(nameof(HasPosts));
    }

    private async Task CountReviewsAsync()
    {
        _reviews = await _store.CountReviewsAsync();
        OnPropertyChanged(nameof(SinceText));
    }

    /// <summary>Keeps "today" true in an app left open past midnight.</summary>
    internal void NoticeANewDay()
    {
        _today = Today();
        AnnounceTheDay();
    }

    // Called when a session closes, so it only awaits (ARCHITECTURE).
    internal async void NoticeAnswers() => await NoticeAnswersAsync();

    private Task NoticeAnswersAsync()
    {
        NoticeChangedEntries();
        return CountReviewsAsync();
    }

    /// <summary>
    /// Brings the page up to date once an entry has come, changed or gone. One
    /// that is no longer known leaves without a word. Someone may be reading,
    /// so what is unfolded stays so, and what did not change is not announced:
    /// drawing an image again loses the place on the page.
    /// </summary>
    internal void NoticeChangedEntries()
    {
        StillWithYou = Updated(StillWithYou, [.. StillWithYou.Select(row => row.Entry)
            .Where(entry => _entries.Contains(entry) && StillKnown.IsTrueOf(entry.ReviewState, _ladder))
            .Select(StillKnownRow)]);
        EntriesOfTheDay = Updated(EntriesOfTheDay, RowsOfTheDay());
        AnnounceTheDay();
    }

    // An entry announces no changes, so a changed one gets a new row
    // (ARCHITECTURE). The others keep theirs.
    private static ImmutableArray<LookBackEntryRow> Updated(
        ImmutableArray<LookBackEntryRow> before, ImmutableArray<LookBackEntryRow> rows)
    {
        ImmutableArray<LookBackEntryRow> updated = [.. rows.Select(row => UpdatedRow(before, row))];
        return updated.SequenceEqual(before) ? before : updated;
    }

    private static LookBackEntryRow UpdatedRow(ImmutableArray<LookBackEntryRow> before, LookBackEntryRow row)
    {
        var old = before.FirstOrDefault(old => old.Entry == row.Entry);
        if (old is not null && old.ShowsTheSameAs(row))
            return old;

        if (old is { IsOpen: true })
            row.Toggle();
        return row;
    }

    // The day

    private OldDays Days()
    {
        var written = _entries.Select(entry => entry.CreatedOn)
            .Concat(_log.All.Select(post => post.CreatedOn))
            .GroupBy(day => day)
            .ToDictionary(day => day.Key, day => day.Count());
        return new OldDays(written, _shown, _today);
    }

    public bool HasDay => _day is not null;

    /// <summary>Such as "A year ago this week", or null for no day.</summary>
    public string? Heading => _day is { } day ? TimeText.Ago(day, _today) : null;

    /// <summary>
    /// Such as "Monday 22 December 2025", or null for no day. Announced only
    /// when a day is shown, which the view goes to the top of the page for.
    /// </summary>
    public string? Date => _day is { } day ? TimeText.Day(day) : null;

    /// <summary>
    /// The day's log. It cannot change while the page is open, since a post is
    /// only changed on the log's own page.
    /// </summary>
    public ImmutableArray<LogPostText> Posts { get; private set; } = [];

    public bool HasPosts => !Posts.IsEmpty;

    private ImmutableArray<LookBackEntryRow> _entriesOfTheDay = [];

    /// <summary>What was written in the diary that day, in the order it was.</summary>
    public ImmutableArray<LookBackEntryRow> EntriesOfTheDay
    {
        get => _entriesOfTheDay;
        private set
        {
            if (value == _entriesOfTheDay)
                return;

            _entriesOfTheDay = value;
            OnPropertyChanged(nameof(EntriesOfTheDay));
            OnPropertyChanged(nameof(HasEntries));
        }
    }

    public bool HasEntries => !EntriesOfTheDay.IsEmpty;

    private LookBackStep? _earlier;
    private LookBackStep? _later;

    /// <summary>The written day before this one, or null.</summary>
    public LookBackStep? Earlier
    {
        get => _earlier;
        private set => SetField(ref _earlier, value);
    }

    /// <summary>The written day after this one, or null.</summary>
    public LookBackStep? Later
    {
        get => _later;
        private set => SetField(ref _later, value);
    }

    /// <summary>False when there is no other day to show.</summary>
    public bool CanShowAnother => Days().HasOtherThan(_day);

    // Bound to the buttons: each only awaits (ARCHITECTURE).
    public async void ShowEarlier() => await ShowAsync(Earlier?.Day ?? _day);

    public async void ShowLater() => await ShowAsync(Later?.Day ?? _day);

    public async void ShowAnother() => await ShowAnotherAsync();

    internal Task ShowAnotherAsync() => ShowAsync(Days().AnyBut(_day, _random) ?? _day);

    private async Task ShowAsync(DateOnly? day)
    {
        _day = day;
        Posts = PostsOfTheDay();
        EntriesOfTheDay = RowsOfTheDay();
        AnnounceTheDay();
        OnPropertyChanged(nameof(Posts));
        OnPropertyChanged(nameof(HasPosts));
        OnPropertyChanged(nameof(Date));
        if (day is not { } shown)
            return;

        _shown[shown] = _today;
        foreach (var (old, shownOn) in _shown.ToList())
        {
            if (OldDays.IsForgotten(shownOn, _today))
                _shown.Remove(old);
        }

        await _shownDays.RememberAsync(_shown);
    }

    private LookBackStep? StepTo(DateOnly? day, DateOnly from) => day is not { } other
        ? null
        : new LookBackStep(other, TimeText.Step(from, other), FirstLineOf(other));

    private ImmutableArray<TextPiece> FirstLineOf(DateOnly day) =>
        _log.PostsOf(day) is [var first, ..]
            ? MarkdownReader.FirstLine(first.Body)
            : new EntryRow(EntriesOf(day).First(), dayHeading: null).Headline;

    private IEnumerable<Entry> EntriesOf(DateOnly day) =>
        _entries.Where(entry => entry.CreatedOn == day).OrderBy(entry => entry.CreatedAt);

    private ImmutableArray<LogPostText> PostsOfTheDay() => _day is not { } day
        ? []
        : [.. _log.PostsOf(day).Select(post => new LogPostText(post))];

    private ImmutableArray<LookBackEntryRow> RowsOfTheDay() => _day is not { } day
        ? []
        : [.. EntriesOf(day).Select(entry => new LookBackEntryRow(
            entry, TagText.Show(entry.Tags), openInDiary: () => _openEntry(entry)))];

    private void AnnounceTheDay()
    {
        var days = Days();
        Earlier = _day is { } from ? StepTo(days.Before(from), from) : null;
        Later = _day is { } start ? StepTo(days.After(start), start) : null;

        OnPropertyChanged(nameof(HasDay));
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(CanShowAnother));
        OnPropertyChanged(nameof(SinceText));
    }

    // Still with you

    private ImmutableArray<LookBackEntryRow> _stillWithYou = [];

    /// <summary>
    /// A few of the entries that are still known (<see cref="StillKnown"/>),
    /// others each day. Never how many there are: that number can go down
    /// (DESIGN §5).
    /// </summary>
    public ImmutableArray<LookBackEntryRow> StillWithYou
    {
        get => _stillWithYou;
        private set
        {
            if (value == _stillWithYou)
                return;

            _stillWithYou = value;
            OnPropertyChanged(nameof(StillWithYou));
            OnPropertyChanged(nameof(HasStillWithYou));
        }
    }

    public bool HasStillWithYou => !StillWithYou.IsEmpty;

    // Not those of the day itself, which are on the page already.
    private ImmutableArray<LookBackEntryRow> PickStillKnown(DateOnly? except)
    {
        var known = _entries
            .Where(entry => entry.CreatedOn != except && StillKnown.IsTrueOf(entry.ReviewState, _ladder))
            .ToArray();
        _random.Shuffle(known);

        return [.. known.Take(FewEntries).OrderBy(entry => entry.CreatedAt).Select(StillKnownRow)];
    }

    private LookBackEntryRow StillKnownRow(Entry entry) => new(
        entry, TimeText.ShortDay(entry.CreatedOn), openInDiary: () => _openEntry(entry));

    // The whole diary

    /// <summary>
    /// Such as "Kept since 3 October 2025: 412 entries and 1,906 reviews."
    /// These only grow, unless someone deletes something. Not how many days had
    /// something on them: beside the first day, that tells how many had not
    /// (DESIGN §5).
    /// </summary>
    public string SinceText
    {
        get
        {
            var days = _entries.Select(entry => entry.CreatedOn)
                .Concat(_log.All.Select(post => post.CreatedOn)).ToList();
            if (days.Count == 0)
                return "";

            string?[] counts =
            [
                _entries.Count == 0 ? null : Count(_entries.Count, "entry", "entries"),
                _reviews == 0 ? null : Count(_reviews, "review", "reviews"),
            ];
            var said = string.Join(" and ", counts.OfType<string>());
            return $"Kept since {TimeText.ShortDay(days.Min())}{(said == "" ? "" : $": {said}")}.";
        }
    }

    private static string Count(int number, string one, string many) =>
        $"{number.ToString("N0", CultureInfo.InvariantCulture)} {(number == 1 ? one : many)}";
}
