// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>What of the diary to search.</summary>
public enum SearchKind
{
    Everything,
    Entries,
    Papers,
    DailyLog,
}

/// <summary>One of the kinds to choose from.</summary>
public sealed class SearchKindChoice : ViewModelBase
{
    private readonly Action<SearchKind> _choose;
    private bool _isChosen;

    internal SearchKindChoice(SearchKind kind, string name, Action<SearchKind> choose)
    {
        Kind = kind;
        Name = name;
        _choose = choose;
        _isChosen = kind == SearchKind.Everything;
    }

    public SearchKind Kind { get; }

    public string Name { get; }

    public bool IsChosen
    {
        get => _isChosen;
        internal set => SetField(ref _isChosen, value);
    }

    public void Choose() => _choose(Kind);
}
