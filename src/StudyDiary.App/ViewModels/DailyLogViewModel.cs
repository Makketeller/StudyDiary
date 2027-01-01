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
/// The daily log (DESIGN §8): the days something was written on, newest first,
/// and the chosen day's posts. A day with nothing on it is not listed, so a
/// gap is never something to look at. Made by the diary, which opens the
/// writing sheet and entries for it.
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

    private ImmutableArray<LogDayRow> _days = [];
    private DateOnly? _selected;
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
            store, attachments, files, clock, panels, added: Add, closed: () => _write(null));
        ShowDays(select: _posts.Count == 0 ? null : _posts.Max(post => post.CreatedOn));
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

    // The days, for the list

    /// <summary>Replaced as a whole when a post comes, changes or goes.</summary>
    public ImmutableArray<LogDayRow> Days
    {
        get => _days;
        private set
        {
            _days = value;
            OnPropertyChanged(nameof(Days));
            OnPropertyChanged(nameof(HasPosts));
        }
    }

    public LogDayRow? SelectedDay
    {
        get => Days.FirstOrDefault(row => row.Day == _selected);
        set
        {
            if (value?.Day == _selected)
                return;

            _selected = value?.Day;
            PostToDelete = null;
            AnnounceThePage();
        }
    }

    /// <summary>Puts a day on the page.</summary>
    internal void Show(DateOnly day)
    {
        Reading = null;
        SelectedDay = Days.FirstOrDefault(row => row.Day == day);
    }

    /// <summary>
    /// Puts posts that came from elsewhere in the list. The day on the page
    /// stays there, and so does the text being read.
    /// </summary>
    internal void Show(IReadOnlyList<DayLog> posts)
    {
        if (posts.Count == 0)
            return;

        _posts.AddRange(posts);
        ListDays(select: _selected ?? posts[^1].CreatedOn);
        Reading?.NoticeNewPosts();
    }

    private void ShowDays(DateOnly? select)
    {
        ListDays(select);
        // It holds the posts as they were.
        Reading = null;
    }

    private void ListDays(DateOnly? select)
    {
        var rows = ImmutableArray.CreateBuilder<LogDayRow>();
        foreach (var posts in _posts.GroupBy(post => post.CreatedOn).OrderByDescending(day => day.Key))
        {
            var day = posts.Key;
            var isNewMonth = rows.Count == 0
                || (rows[^1].Day.Year, rows[^1].Day.Month) != (day.Year, day.Month);
            rows.Add(new LogDayRow(
                day,
                isNewMonth ? TimeText.Month(day) : null,
                MarkdownReader.FirstLine(posts.MinBy(post => post.CreatedAt)!.Body)));
        }

        // A list on screen may drop its selection along with its rows, so it
        // is set after them.
        Days = rows.ToImmutable();
        _selected = select;
        AnnounceThePage();
    }

    // The chosen day, for the page

    /// <summary>Such as "Tuesday 22 December 2026", or null for no day.</summary>
    public string? Heading => _selected is { } day ? TimeText.Day(day) : null;

    public ImmutableArray<LogPostRow> Posts => _selected is not { } day
        ? []
        : [.. PostsOf(day).Select(post => new LogPostRow(
            post, edit: () => Edit(post), askToDelete: () => PostToDelete = post))];

    /// <summary>What was written in the diary that day, in the same order.</summary>
    public ImmutableArray<LogEntryRow> EntriesOfTheDay => _selected is not { } day
        ? []
        : [.. _entries
            .Where(entry => entry.CreatedOn == day)
            .OrderBy(entry => entry.CreatedAt)
            .Select(entry => new LogEntryRow(entry, open: () => _openEntry(entry)))];

    public bool HasEntries => !EntriesOfTheDay.IsEmpty;

    /// <summary>Brings the page up to date once the diary's entries changed.</summary>
    internal void NoticeChangedEntries()
    {
        OnPropertyChanged(nameof(EntriesOfTheDay));
        OnPropertyChanged(nameof(HasEntries));
        Reading?.NoticeChangedEntries();
    }

    private void AnnounceThePage()
    {
        OnPropertyChanged(nameof(SelectedDay));
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(Posts));
        NoticeChangedEntries();
    }

    // Reading back

    /// <summary>
    /// The log as one text, or null while its list and page are shown. It stays
    /// while someone looks at an entry in the diary, and is gone once the app
    /// closes.
    /// </summary>
    public LogReadingViewModel? Reading
    {
        get => _reading;
        private set
        {
            if (SetField(ref _reading, value))
                OnPropertyChanged(nameof(IsReading));
        }
    }

    public bool IsReading => Reading is not null;

    /// <summary>Reads from the day on the page towards now.</summary>
    public void Read()
    {
        if (!HasPosts)
            return;

        PostToDelete = null;
        Reading = new LogReadingViewModel(
            this, from: _selected ?? Days[0].Day, _entries, _openEntry, openDay: Show, close: () => Reading = null);
    }

    // Writing

    /// <summary>Writes for today, whichever day is on the page.</summary>
    public void Write()
    {
        PostToDelete = null;
        _newPost.StartOn(DateOnly.FromDateTime(_clock.GetLocalNow().DateTime));
        _write(_newPost);
    }

    private void Add(DayLog post)
    {
        _posts.Add(post);
        ShowDays(select: post.CreatedOn);
    }

    private void Edit(DayLog post)
    {
        PostToDelete = null;
        _write(new EditDayLogViewModel(post, _store, Attachments, _files, _clock, _panels, finished: () =>
        {
            _write(null);
            ShowDays(_selected);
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
        ShowDays(select: _posts.Exists(other => other.CreatedOn == post.CreatedOn)
            ? post.CreatedOn
            : NearestDayTo(post.CreatedOn));
    }

    // The day before, or the one after when there is none before. It is where
    // the list closes up.
    private DateOnly? NearestDayTo(DateOnly gone)
    {
        var days = _posts.Select(post => post.CreatedOn).Distinct().Order().ToList();

        return days.Count == 0 ? null
            : days.Exists(day => day < gone) ? days.Last(day => day < gone)
            : days[0];
    }
}
