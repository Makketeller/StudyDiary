// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Reading back through the daily log (DESIGN §8): the written days as one
/// text, from a chosen day towards now. It changes nothing in the diary and
/// keeps nothing about the reading. Made by the log, whose page it covers.
/// </summary>
public sealed class LogReadingViewModel : ViewModelBase
{
    // About a screen or two. More come as the text is scrolled, so that a log
    // of many years opens as fast as a new one.
    private const int DaysAtATime = 7;

    private readonly DailyLogViewModel _log;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly Action<Entry> _openEntry;
    private readonly Action<DateOnly> _openDay;
    private readonly Action _close;

    /// <param name="entries">The diary's own collection, as it changes.</param>
    /// <param name="openEntry">Shows an entry in the diary.</param>
    /// <param name="openDay">Leaves the reading for a day on the log's page.</param>
    /// <param name="close">Leaves the reading for the page as it was.</param>
    internal LogReadingViewModel(
        DailyLogViewModel log,
        DateOnly from,
        IReadOnlyCollection<Entry> entries,
        Action<Entry> openEntry,
        Action<DateOnly> openDay,
        Action close)
    {
        _log = log;
        _entries = entries;
        _openEntry = openEntry;
        _openDay = openDay;
        _close = close;
        StartFrom(from);
    }

    /// <summary>Where the images in the posts and the entries are.</summary>
    public IAttachments Attachments => _log.Attachments;

    /// <summary>The days read so far, the oldest first.</summary>
    public ObservableCollection<LogReadingDay> Days { get; } = [];

    /// <summary>True once the newest day is among them.</summary>
    public bool IsAtTheEnd => Days.Count > 0 && Days[^1].Day == _log.Days[0].Day;

    /// <summary>Adds the days that come next, if there are any.</summary>
    public void ReadOn()
    {
        if (IsAtTheEnd)
            return;

        var last = Days[^1].Day;
        AddDays(day => day > last);
    }

    public void Close() => _close();

    // Where to begin

    /// <summary>The written day before the first one here, or null.</summary>
    public DayStep? Earlier => StepTo(_log.Days.FirstOrDefault(row => row.Day < Days[0].Day));

    /// <summary>
    /// The first day of the log, or null when it is here already or is the one
    /// that <see cref="Earlier"/> leads to.
    /// </summary>
    public DayStep? First =>
        _log.Days[^1] is var first && first.Day < Days[0].Day && first.Day != Earlier?.Day
            ? new DayStep(first.Day, "Where your log begins", first.Preview)
            : null;

    public void StartEarlier() => StartFrom(Earlier?.Day ?? Days[0].Day);

    public void StartFromTheFirst() => StartFrom(_log.Days[^1].Day);

    private DayStep? StepTo(LogDayRow? row) => row is null
        ? null
        : new DayStep(row.Day, TimeText.Step(Days[0].Day, row.Day), row.Preview);

    private void StartFrom(DateOnly start)
    {
        Days.Clear();
        AddDays(day => day >= start);
        OnPropertyChanged(nameof(Earlier));
        OnPropertyChanged(nameof(First));
    }

    // The log lists its days newest first.
    private void AddDays(Func<DateOnly, bool> isWanted)
    {
        foreach (var row in _log.Days.Reverse().Where(row => isWanted(row.Day)).Take(DaysAtATime))
        {
            var day = new LogReadingDay(
                row.Day,
                PostsOf(row.Day),
                open: () => _openDay(row.Day));
            FillEntries(day);
            Days.Add(day);
        }

        OnPropertyChanged(nameof(IsAtTheEnd));
    }

    private ImmutableArray<LogPostText> PostsOf(DateOnly day) =>
        [.. _log.PostsOf(day).Select(post => new LogPostText(post))];

    private void FillEntries(LogReadingDay day) => day.Entries =
        [.. _entries
            .Where(entry => entry.CreatedOn == day.Day)
            .OrderBy(entry => entry.CreatedAt)
            .Select(entry => UnfoldingEntryRow.OnItsDay(entry, openInDiary: () => _openEntry(entry)))];

    /// <summary>
    /// Brings the text up to date once an entry has come, changed or gone.
    /// </summary>
    internal void NoticeChangedEntries()
    {
        foreach (var day in Days)
            FillEntries(day);
    }

    /// <summary>
    /// Brings the text up to date once posts have come from elsewhere. A day
    /// newer than those here is read on to, like any other.
    /// </summary>
    internal void NoticeNewPosts()
    {
        // The others keep what is drawn, so the place on the page stays.
        foreach (var day in Days.Where(day => day.Posts.Length != _log.PostsOf(day.Day).Count))
            day.Posts = PostsOf(day.Day);

        OnPropertyChanged(nameof(IsAtTheEnd));
    }
}
