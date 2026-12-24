// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;
using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A paper's own table of contents. The rows are one list, and a closed row
/// keeps those under it out of that list.
/// </summary>
public sealed class OutlineViewModel : ViewModelBase
{
    // More would be a wall of text, so a thesis begins with its chapters.
    private const int MostOpenAtFirst = 40;

    private readonly ImmutableArray<OutlineRow> _all;
    private ReadingPlace _place = new(1);

    /// <param name="pages">Their sizes, to know how far down one a line leads.</param>
    internal OutlineViewModel(
        ImmutableArray<OutlineItem> items, ImmutableArray<PageSize> pages, Action<PdfPlace> goTo)
    {
        var isOpen = items.Length <= MostOpenAtFirst;
        _all =
        [
            .. items.Select((item, i) => new OutlineRow(
                item, DownOf(item.To, pages),
                hasMore: i + 1 < items.Length && items[i + 1].Depth > item.Depth, isOpen,
                goTo, changed: ShowRows)),
        ];
        ShowRows();
    }

    public bool HasRows => !_all.IsEmpty;

    /// <summary>What is not in a closed row, in order.</summary>
    public ImmutableArray<OutlineRow> Rows { get; private set => SetField(ref field, value); } = [];

    // Near enough to mark a row by, without taking every page apart first: a
    // page that is turned gives another place on it.
    private static double DownOf(PdfPlace? to, ImmutableArray<PageSize> pages) =>
        to?.Y is { } y ? Math.Clamp(1 - y / pages[to.Page - 1].Height, 0, 1) : 0;

    /// <summary>Where the window begins, which marks the row it falls under.</summary>
    internal ReadingPlace Place
    {
        get => _place;
        set
        {
            if (SetField(ref _place, value))
                MarkWhereItIs();
        }
    }

    private void ShowRows()
    {
        var rows = ImmutableArray.CreateBuilder<OutlineRow>();
        int? closed = null;
        foreach (var row in _all)
        {
            if (row.Depth > closed)
                continue;

            closed = row.IsOpen ? null : row.Depth;
            rows.Add(row);
        }

        Rows = rows.ToImmutable();
        MarkWhereItIs();
    }

    // The last one that begins above the top of the window or just under it, or
    // the closed one it is in.
    private void MarkWhereItIs()
    {
        const double JustUnder = 0.12;
        // Counted in pages, since a window can begin above the page it is mostly on.
        var here = Rows.LastOrDefault(row => row.Page + row.Down <= Place.Page + Place.Down + JustUnder);
        foreach (var row in _all)
            row.IsHere = row == here;
    }
}

/// <summary>One line of a table of contents.</summary>
public sealed class OutlineRow : ViewModelBase
{
    private readonly OutlineItem _item;
    private readonly Action<PdfPlace> _goTo;
    private readonly Action _changed;

    internal OutlineRow(
        OutlineItem item, double down, bool hasMore, bool isOpen, Action<PdfPlace> goTo, Action changed)
    {
        _item = item;
        _goTo = goTo;
        _changed = changed;
        Down = down;
        HasMore = hasMore;
        IsOpen = isOpen;
    }

    public string Title => _item.Title;

    public int Depth => _item.Depth;

    /// <summary>Null for one that leads nowhere.</summary>
    public int? Page => _item.To?.Page;

    /// <summary>How far down its page it begins, from 0 to 1.</summary>
    internal double Down { get; }

    /// <summary>Whether there are lines under it.</summary>
    public bool HasMore { get; }

    public bool IsOpen
    {
        get;
        private set
        {
            if (SetField(ref field, value))
                OnPropertyChanged(nameof(OpenText));
        }
    }

    /// <summary>What a click on its arrow does, for who cannot see it.</summary>
    public string OpenText => IsOpen ? "Hide what is under it" : "Show what is under it";

    public bool IsHere { get; internal set => SetField(ref field, value); }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        _changed();
    }

    public void Go()
    {
        if (_item.To is { } place)
            _goTo(place);
        else if (HasMore)
            Toggle();
    }
}
