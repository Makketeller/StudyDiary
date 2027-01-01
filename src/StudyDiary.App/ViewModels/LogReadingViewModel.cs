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
/// Reading back through the daily log as a book (DESIGN §8): every written day
/// from the first to the newest, open at one of them. It changes nothing in the
/// diary and keeps nothing about the reading. What fits on a page is the view's
/// to find out. Made by the log, whose page it covers.
/// </summary>
public sealed class LogReadingViewModel : ViewModelBase
{
    private readonly DailyLogViewModel _log;
    private readonly DateOnly? _bookmark;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly Action<Entry> _openEntry;
    private readonly Action<DateOnly> _openDay;
    private readonly Action _close;

    private ImmutableArray<LogReadingMonth> _months = [];
    private ImmutableArray<LogReadingDay> _days = [];
    private int _place;
    private LogReadingDay? _slip;

    /// <param name="from">Where it opens. The next written day when nothing is on this one.</param>
    /// <param name="hasBookmark">Whether that day is one to find back to.</param>
    /// <param name="entries">The diary's own collection, as it changes.</param>
    /// <param name="openEntry">Shows an entry in the diary.</param>
    /// <param name="openDay">Leaves the book for a day on the log's page.</param>
    /// <param name="close">Leaves the book for the page as it was.</param>
    internal LogReadingViewModel(
        DailyLogViewModel log,
        DateOnly from,
        bool hasBookmark,
        IReadOnlyCollection<Entry> entries,
        Action<Entry> openEntry,
        Action<DateOnly> openDay,
        Action close)
    {
        _log = log;
        _bookmark = hasBookmark ? from : null;
        _entries = entries;
        _openEntry = openEntry;
        _openDay = openDay;
        _close = close;
        Fill();
        _place = PlaceOf(from);
    }

    /// <summary>Where the images in the posts and the entries are.</summary>
    public IAttachments Attachments => _log.Attachments;

    /// <summary>
    /// The whole log, the oldest month first. Replaced as a whole when a post or
    /// an entry comes, changes or goes.
    /// </summary>
    public ImmutableArray<LogReadingMonth> Months => _months;

    /// <summary>The same days, not in months.</summary>
    internal ImmutableArray<LogReadingDay> Days => _days;

    /// <summary>
    /// Which of the written days the book is open at, counted from the first.
    /// Moved by the slider and by turning pages.
    /// </summary>
    public int Place
    {
        get => _place;
        set => SetField(ref _place, Math.Clamp(value, 0, LastPlace));
    }

    public int LastPlace => _days.Length - 1;

    public bool HasMoreThanADay => LastPlace > 0;

    /// <summary>Where the slider begins, such as "March 2025".</summary>
    public string FirstMonth => _months[0].Name;

    public void Close() => _close();

    // What was learned on a day

    /// <summary>The day whose entries lie over the book on a slip of paper, or null.</summary>
    public LogReadingDay? Slip
    {
        get => _slip;
        private set => SetField(ref _slip, value);
    }

    internal void ShowSlip(LogReadingDay day)
    {
        // A single one has nothing to choose from.
        if (day.Entries is [{ IsOpen: false } only])
            only.Toggle();
        Slip = day;
    }

    public void CloseSlip() => Slip = null;

    private void OpenEntry(Entry entry)
    {
        Slip = null;
        _openEntry(entry);
    }

    /// <summary>Brings the book up to date once an entry has come, changed or gone.</summary>
    internal void NoticeChangedEntries() => FillAgain();

    /// <summary>
    /// Brings it up to date once posts have come from elsewhere. It stays open
    /// at the same day.
    /// </summary>
    internal void NoticeNewPosts() => FillAgain();

    private void FillAgain()
    {
        var day = _days[_place].Day;
        Fill();
        _place = PlaceOf(day);
        Slip = null;
        OnPropertyChanged(nameof(Months));
        OnPropertyChanged(nameof(LastPlace));
        OnPropertyChanged(nameof(HasMoreThanADay));
        OnPropertyChanged(nameof(FirstMonth));
        OnPropertyChanged(nameof(Place));
    }

    private void Fill()
    {
        // Each looked up by its day, since a log can be many years long.
        var entries = _entries.ToLookup(entry => entry.CreatedOn);
        _days =
        [
            .. _log.All.GroupBy(post => post.CreatedOn).OrderBy(posts => posts.Key).Select(posts => new LogReadingDay(
                posts.Key,
                [.. posts.OrderBy(post => post.CreatedAt).Select(post => new LogPostText(post))],
                [.. entries[posts.Key].OrderBy(entry => entry.CreatedAt)
                    .Select(entry => UnfoldingEntryRow.OnItsDay(entry, openInDiary: () => OpenEntry(entry)))],
                hasBookmark: posts.Key == _bookmark,
                open: () => _openDay(posts.Key))),
        ];
        _months =
        [
            .. _days.GroupBy(day => (day.Day.Year, day.Day.Month))
                .Select(days => new LogReadingMonth(TimeText.Month(days.First().Day), [.. days])),
        ];
    }

    private int PlaceOf(DateOnly day) => Math.Min(_days.Count(written => written.Day < day), LastPlace);
}
