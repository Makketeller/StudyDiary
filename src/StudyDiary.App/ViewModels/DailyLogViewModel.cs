// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The daily log (DESIGN §8): one day at a time, today first. The written days
/// can be stepped through, chosen among all of them, or read as a book. A day
/// with nothing on it is passed over, so a gap is never something to look at.
/// Made by the diary, which opens the writing sheet and entries for it.
/// </summary>
public sealed class DailyLogViewModel : ViewModelBase
{
    private readonly IDayLogStore _store;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly WritingPanels _panels;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly Action<WritingViewModel?> _write;
    private readonly Action<Entry> _openEntry;
    private readonly NewDayLogViewModel _newPost;
    private readonly List<DayLog> _posts;

    // What is called "Today" on the page, until it is looked at anew.
    private DateOnly _today;
    private DateOnly _day;
    private bool _showsAllDays;
    private WritingViewModel? _writing;
    private ImmutableArray<UnfoldingEntryRow> _entriesOfTheDay = [];
    private bool _isLearnedOpen;
    private DayLog? _postToDelete;
    private LogReadingViewModel? _reading;

    /// <param name="entries">The diary's own collection, as it changes.</param>
    /// <param name="write">Shows a writing sheet, or with null closes it.</param>
    /// <param name="openEntry">Shows an entry in the diary.</param>
    internal DailyLogViewModel(
        IDayLogStore store,
        IAttachments attachments,
        IFilePicker files,
        TimeProvider clock,
        WritingPanels panels,
        IEnumerable<DayLog> posts,
        IReadOnlyCollection<Entry> entries,
        Action<WritingViewModel?> write,
        Action<Entry> openEntry)
    {
        _store = store;
        Attachments = attachments;
        _files = files;
        _clock = clock;
        _panels = panels;
        _posts = [.. posts];
        _entries = entries;
        _write = write;
        _openEntry = openEntry;
        _newPost = new NewDayLogViewModel(
            store, attachments, files, clock, panels, added: Add, closed: PutThePenDown);
        _today = _day = Today();
        FillEntries();
    }

    /// <summary>Where the images in the posts are.</summary>
    public IAttachments Attachments { get; }

    public bool HasPosts => _posts.Count > 0;

    /// <summary>True when a new post was begun and is not saved.</summary>
    internal bool HasUnsavedWords => _newPost.HasWords;

    /// <summary>Every post, in no promised order.</summary>
    internal IReadOnlyList<DayLog> All => _posts;

    /// <summary>
    /// What was written on a day, in the order it was. Empty for most days.
    /// </summary>
    public IReadOnlyList<DayLog> PostsOf(DateOnly day) =>
        [.. _posts.Where(post => post.CreatedOn == day).OrderBy(post => post.CreatedAt)];

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    // Which day is on the page

    /// <summary>Shows today, as every visit begins.</summary>
    internal void Open()
    {
        _today = Today();
        Show(_today);
    }

    /// <summary>Puts a day on the page. One with nothing on it gives way to today.</summary>
    internal void Show(DateOnly day)
    {
        Reading = null;
        ShowsAllDays = false;
        Writing = null;
        Stand(day);
    }

    /// <summary>
    /// Calls the days by their names again once midnight has passed. Words that
    /// are being written stay with the day they were begun on.
    /// </summary>
    internal void NoticeANewDay()
    {
        if (_today == Today())
            return;

        var wasToday = IsToday;
        _today = Today();
        Stand(wasToday && Writing is null ? _today : _day);
    }

    /// <summary>
    /// Puts posts that came from elsewhere in the log. The day on the page
    /// stays there, and so does the book.
    /// </summary>
    internal void Show(IReadOnlyList<DayLog> posts)
    {
        if (posts.Count == 0)
            return;

        _posts.AddRange(posts);
        AnnounceThePage();
        Reading?.NoticeNewPosts();
    }

    private void Stand(DateOnly day)
    {
        var next = day == _today || Writing is not null || _posts.Exists(post => post.CreatedOn == day) ? day : _today;
        if (next != _day)
        {
            _day = next;
            IsLearnedOpen = false;
        }

        PostToDelete = null;
        AnnounceThePage();
    }

    private void AnnounceThePage()
    {
        OnPropertyChanged(nameof(HasPosts));
        OnPropertyChanged(nameof(IsToday));
        OnPropertyChanged(nameof(IsAnEarlierDay));
        OnPropertyChanged(nameof(HasWritingBox));
        OnPropertyChanged(nameof(HasPuff));
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(UnderHeading));
        OnPropertyChanged(nameof(EarlierDay));
        OnPropertyChanged(nameof(LaterDay));
        OnPropertyChanged(nameof(Posts));
        OnPropertyChanged(nameof(HasPostsOnTheDay));
        OnPropertyChanged(nameof(LearnedText));
        OnPropertyChanged(nameof(Months));
        FillEntries();
    }

    public bool IsToday => _day == _today;

    /// <summary>True on any other day, which can be read on from.</summary>
    public bool IsAnEarlierDay => !IsToday && HasPostsOnTheDay;

    /// <summary>"Today", "Yesterday", or such as "Saturday 26 December".</summary>
    public string Heading => NameOf(_day);

    /// <summary>
    /// The date of a day that is called by its name, and how long ago any other
    /// was. Empty for one still to come, as after setting the clock back.
    /// </summary>
    public string UnderHeading =>
        _day > _today ? ""
        : _day >= _today.AddDays(-1) ? TimeText.Day(_day)
        : TimeText.Ago(_day, _today);

    private string NameOf(DateOnly day) =>
        day == _today.AddDays(-1) ? "Yesterday" : TimeText.DayHeading(day, _today);

    // One written day after another, with today at the end of them

    /// <summary>The name of the written day before this one, or null for none.</summary>
    public string? EarlierDay => Before(_day) is { } day ? NameOf(day) : null;

    /// <summary>The name of the next one, or null for none. Today is always one.</summary>
    public string? LaterDay => After(_day) is { } day ? NameOf(day) : null;

    public void ShowEarlier()
    {
        if (Before(_day) is { } day)
            Show(day);
    }

    public void ShowLater()
    {
        if (After(_day) is { } day)
            Show(day);
    }

    public void ShowToday() => Show(_today);

    private IEnumerable<DateOnly> DaysToShow => _posts.Select(post => post.CreatedOn).Append(_today);

    private DateOnly? Before(DateOnly day) => DaysToShow.Where(other => other < day).Select(other => (DateOnly?)other).Max();

    private DateOnly? After(DateOnly day) => DaysToShow.Where(other => other > day).Select(other => (DateOnly?)other).Min();

    // What is on the day

    public ImmutableArray<LogPostRow> Posts =>
        [.. PostsOf(_day).Select(post => new LogPostRow(
            post, edit: () => Edit(post), askToDelete: () => PostToDelete = post))];

    public bool HasPostsOnTheDay => _posts.Exists(post => post.CreatedOn == _day);

    /// <summary>What was written in the diary that day, in the same order.</summary>
    public ImmutableArray<UnfoldingEntryRow> EntriesOfTheDay => _entriesOfTheDay;

    public bool HasEntries => !EntriesOfTheDay.IsEmpty;

    /// <summary>Such as "Two things you learned that day".</summary>
    public string LearnedText =>
        $"{CountText.Things(EntriesOfTheDay.Length)} you learned {(IsToday ? "today" : "that day")}";

    /// <summary>Whether those entries are listed, or only that line says they are there.</summary>
    public bool IsLearnedOpen
    {
        get => _isLearnedOpen;
        private set => SetField(ref _isLearnedOpen, value);
    }

    public void ToggleLearned() => IsLearnedOpen = !IsLearnedOpen;

    /// <summary>Brings the page up to date once the diary's entries changed.</summary>
    internal void NoticeChangedEntries()
    {
        FillEntries();
        Reading?.NoticeChangedEntries();
    }

    private void FillEntries()
    {
        var updated = UnfoldingEntryRow.Updated(
            _entriesOfTheDay,
            [.. _entries
                .Where(entry => entry.CreatedOn == _day)
                .OrderBy(entry => entry.CreatedAt)
                .Select(entry => UnfoldingEntryRow.OnItsDay(entry, openInDiary: () => _openEntry(entry)))]);
        if (updated == _entriesOfTheDay)
            return;

        _entriesOfTheDay = updated;
        OnPropertyChanged(nameof(EntriesOfTheDay));
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(LearnedText));
    }

    // All days

    /// <summary>Whether the written days are there to choose from, in place of the one day.</summary>
    public bool ShowsAllDays
    {
        get => _showsAllDays;
        private set
        {
            if (!SetField(ref _showsAllDays, value))
                return;

            OnPropertyChanged(nameof(ShowsDay));
            OnPropertyChanged(nameof(HasPuff));
            OnPropertyChanged(nameof(Months));
        }
    }

    public bool ShowsDay => !ShowsAllDays && !IsReading;

    public void ShowAllDays()
    {
        PostToDelete = null;
        Writing = null;
        ShowsAllDays = true;
    }

    public void CloseAllDays() => ShowsAllDays = false;

    /// <summary>
    /// The written days by month, the newest month first. Within one they run as
    /// in a calendar, without the days that have nothing. Empty until they are
    /// asked for.
    /// </summary>
    public ImmutableArray<LogMonth> Months => !ShowsAllDays
        ? []
        : [.. _posts
            .GroupBy(post => post.CreatedOn)
            .OrderBy(day => day.Key)
            .Select(posts => new LogDayRow(
                posts.Key,
                MarkdownReader.FirstLine(posts.MinBy(post => post.CreatedAt)!.Body),
                isOnThePage: posts.Key == _day,
                open: () => Show(posts.Key)))
            .GroupBy(row => (row.Day.Year, row.Day.Month))
            .Reverse()
            .Select(days => new LogMonth(TimeText.Month(days.First().Day), [.. days]))];

    // Reading back

    /// <summary>
    /// The log as a book, or null while it is closed. It stays open while
    /// someone looks at an entry in the diary, and is gone once the app closes.
    /// </summary>
    public LogReadingViewModel? Reading
    {
        get => _reading;
        private set
        {
            if (!SetField(ref _reading, value))
                return;

            OnPropertyChanged(nameof(IsReading));
            OnPropertyChanged(nameof(ShowsDay));
            OnPropertyChanged(nameof(HasPuff));
        }
    }

    public bool IsReading => Reading is not null;

    /// <summary>Opens the book on the day on the page, with a bookmark there.</summary>
    public void Read() => Read(from: _day, hasBookmark: true);

    public void ReadFromTheBeginning() => Read(from: DateOnly.MinValue, hasBookmark: false);

    private void Read(DateOnly from, bool hasBookmark)
    {
        if (!HasPosts)
            return;

        PostToDelete = null;
        Writing = null;
        Reading = new LogReadingViewModel(
            this, from, hasBookmark, _entries, _openEntry, openDay: Show, close: () => Reading = null);
    }

    // Writing

    /// <summary>
    /// The words that are being written on the page itself, or null. With more
    /// than words to put in, it goes on on the sheet.
    /// </summary>
    public WritingViewModel? Writing
    {
        get => _writing;
        private set
        {
            if (!SetField(ref _writing, value))
                return;

            OnPropertyChanged(nameof(HasWritingBox));
            OnPropertyChanged(nameof(HasPuff));
        }
    }

    /// <summary>There is only writing for today, or for what was today when it began.</summary>
    public bool HasWritingBox => IsToday || Writing is not null;

    /// <summary>Whether Puff sits here, and not beside the app's name.</summary>
    public bool HasPuff => ShowsDay && HasWritingBox;

    /// <summary>Writes for today, whichever day is on the page.</summary>
    public void Write()
    {
        if (Writing is not null)
            return;

        Open();
        _newPost.StartOn(_today);
        Writing = _newPost;
    }

    /// <summary>
    /// Takes the words to the writing sheet, which has images, formulas and all
    /// the rest.
    /// </summary>
    public void WriteOnTheSheet()
    {
        if (Writing is not { } words)
            return;

        // The sheet first, so that a day without posts is not left for today.
        _write(words);
        Writing = null;
    }

    // Saved or not, on the page or on the sheet.
    private void PutThePenDown()
    {
        if (Writing is null)
            _write(null);
        Writing = null;
        Stand(_day);
    }

    private void Add(DayLog post)
    {
        _posts.Add(post);
        Show(post.CreatedOn);
    }

    private void Edit(DayLog post)
    {
        PostToDelete = null;
        Writing = null;
        _write(new EditDayLogViewModel(post, _store, Attachments, _files, _clock, _panels, finished: () =>
        {
            _write(null);
            // The book holds the posts as they were.
            Show(_day);
        }));
    }

    // Deleting

    /// <summary>
    /// The post the question is about, or null when none is asked: the answer
    /// deletes exactly this one (ARCHITECTURE).
    /// </summary>
    public DayLog? PostToDelete
    {
        get => _postToDelete;
        private set
        {
            if (SetField(ref _postToDelete, value))
                OnPropertyChanged(nameof(IsConfirmingDelete));
        }
    }

    public bool IsConfirmingDelete => PostToDelete is not null;

    public void CancelDelete() => PostToDelete = null;

    // Bound to the question's Delete button: it only awaits (ARCHITECTURE).
    public async void Delete() => await DeleteAsync();

    public async Task DeleteAsync()
    {
        var post = PostToDelete
            ?? throw new InvalidOperationException("No log post is waiting to be deleted.");

        // Cleared before the save, like every answer: a double click finds no
        // question left.
        PostToDelete = null;
        await _store.DeleteDayLogAsync(post.Id);

        _posts.Remove(post);
        // With nothing left on the day, the one before is where the log closes up.
        Show(_posts.Exists(other => other.CreatedOn == _day) || IsToday
            ? _day
            : Before(_day) ?? After(_day) ?? _today);
    }
}
