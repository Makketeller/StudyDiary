// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>Which days a filter lets through.</summary>
public enum DayRange
{
    AnyTime,
    Today,
    ThisWeek,
    OverAMonthAgo,
    OverSixMonthsAgo,
    OverAYearAgo,
    OneDay,
    Between,
    Never,
}

/// <summary>A range and the words it is chosen by.</summary>
public sealed record DayChoice(DayRange Range, string Name);

/// <summary>
/// The part of a filter that asks about a day: when an entry was written, or
/// when its words last changed. Never whether it is ready (DESIGN §4).
/// </summary>
public sealed class DayFilterViewModel : ViewModelBase
{
    private readonly string _verb;
    private readonly Action _changed;

    private DayChoice _selected;
    private DateTime? _firstDay;
    private DateTime? _secondDay;

    /// <param name="verb">What happened on the day, such as "written".</param>
    /// <param name="canBeNever">Whether it may not have happened at all.</param>
    internal DayFilterViewModel(string verb, bool canBeNever, Action changed)
    {
        _verb = verb;
        _changed = changed;

        DayChoice[] choices =
        [
            new(DayRange.AnyTime, "Any time"),
            new(DayRange.Today, "Today"),
            new(DayRange.ThisWeek, "This week"),
            new(DayRange.OverAMonthAgo, "Over a month ago"),
            new(DayRange.OverSixMonthsAgo, "Over six months ago"),
            new(DayRange.OverAYearAgo, "Over a year ago"),
            new(DayRange.OneDay, "On one day"),
            new(DayRange.Between, "Between two days"),
        ];
        Choices = canBeNever ? [.. choices, new(DayRange.Never, "Never")] : choices;
        _selected = Choices[0];
    }

    public IReadOnlyList<DayChoice> Choices { get; }

    public DayChoice Selected
    {
        get => _selected;
        set
        {
            // A drop-down says null while its list is being taken down.
            if (value is null || !SetField(ref _selected, value))
                return;

            OnPropertyChanged(nameof(NeedsADay));
            OnPropertyChanged(nameof(NeedsTwoDays));
            _changed();
        }
    }

    public bool NeedsADay => Selected.Range is DayRange.OneDay or DayRange.Between;

    public bool NeedsTwoDays => Selected.Range is DayRange.Between;

    // DateTime because that is what a calendar on screen hands over. Only the
    // day in it is read.

    public DateTime? FirstDay
    {
        get => _firstDay;
        set
        {
            if (SetField(ref _firstDay, value))
                _changed();
        }
    }

    public DateTime? SecondDay
    {
        get => _secondDay;
        set
        {
            if (SetField(ref _secondDay, value))
                _changed();
        }
    }

    /// <summary>False too while a day is still to be picked.</summary>
    public bool IsOn => Selected.Range switch
    {
        DayRange.AnyTime => false,
        DayRange.OneDay => First is not null,
        DayRange.Between => First is not null || Second is not null,
        _ => true,
    };

    internal void Clear()
    {
        Selected = Choices[0];
        FirstDay = null;
        SecondDay = null;
    }

    /// <param name="day">The day it happened, or null for never.</param>
    internal bool Matches(DateOnly? day, DateOnly today)
    {
        if (!IsOn)
            return true;

        if (Selected.Range == DayRange.Never)
            return day is null;

        return day is { } happened && Selected.Range switch
        {
            DayRange.Today => happened == today,
            DayRange.ThisWeek => happened >= MondayOf(today) && happened <= today,
            DayRange.OverAMonthAgo => happened < today.AddMonths(-1),
            DayRange.OverSixMonthsAgo => happened < today.AddMonths(-6),
            DayRange.OverAYearAgo => happened < today.AddYears(-1),
            DayRange.OneDay => happened == First,
            DayRange.Between => IsBetween(happened),
            _ => throw UnknownRange(),
        };
    }

    /// <summary>Such as "written this week". Only for a filter that is on.</summary>
    internal string Describe() => Selected.Range switch
    {
        DayRange.Today => $"{_verb} today",
        DayRange.ThisWeek => $"{_verb} this week",
        DayRange.OverAMonthAgo => $"{_verb} over a month ago",
        DayRange.OverSixMonthsAgo => $"{_verb} over six months ago",
        DayRange.OverAYearAgo => $"{_verb} over a year ago",
        DayRange.OneDay => $"{_verb} on {TimeText.ShortDay(First!.Value)}",
        DayRange.Between => DescribeBetween(),
        DayRange.Never => $"never {_verb}",
        _ => throw UnknownRange(),
    };

    private DateOnly? First => DayOf(FirstDay);

    private DateOnly? Second => DayOf(SecondDay);

    private static DateOnly? DayOf(DateTime? picked) =>
        picked is { } day ? DateOnly.FromDateTime(day) : null;

    // Both days count, in whichever order they were picked. With one still
    // missing, that side is open.
    private bool IsBetween(DateOnly day)
    {
        var (from, to) = InOrder();
        return (from is null || day >= from) && (to is null || day <= to);
    }

    private string DescribeBetween() => InOrder() switch
    {
        ({ } from, { } to) =>
            $"{_verb} between {TimeText.ShortDay(from)} and {TimeText.ShortDay(to)}",
        ({ } from, null) => $"{_verb} from {TimeText.ShortDay(from)} on",
        (null, { } to) => $"{_verb} up to {TimeText.ShortDay(to)}",
        _ => throw UnknownRange(),
    };

    private (DateOnly? From, DateOnly? To) InOrder() =>
        First > Second ? (Second, First) : (First, Second);

    // DayOfWeek counts from Sunday, a week here from Monday.
    private static DateOnly MondayOf(DateOnly day) =>
        day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    private InvalidOperationException UnknownRange() =>
        new($"There is nothing to ask for {Selected.Range}.");
}
