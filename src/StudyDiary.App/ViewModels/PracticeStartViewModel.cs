// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>Which of the entries practice serves, and in what order.</summary>
public enum PracticeOrder
{
    Shuffled,
    OldestFirst,
    NewestFirst,
    Handful,
}

/// <summary>An order and the words it is chosen by.</summary>
public sealed record PracticeChoice(PracticeOrder Order, string Name);

/// <summary>
/// The one question before free practice starts: how to go through what the
/// diary's list shows (DESIGN §4). Made by the diary, which learns the answer
/// through <c>start</c>.
/// </summary>
public sealed class PracticeStartViewModel : ViewModelBase
{
    private readonly Action<PracticeOrder> _start;
    private readonly Action _cancel;

    private PracticeChoice _selected;

    /// <param name="filter">What the list is narrowed to, or null.</param>
    internal PracticeStartViewModel(
        string? filter, bool canStart, Action<PracticeOrder> start, Action cancel)
    {
        CanStart = canStart;
        What = (canStart, filter) switch
        {
            (false, null) => "There is nothing to practise until you have written an entry with a question.",
            (false, _) => $"{filter}. No entry with a question matches it.",
            (true, null) => "Every entry with a question. To practise only some of them, "
                + "filter the diary's list first.",
            (true, _) => filter,
        };
        _start = start;
        _cancel = cancel;
        _selected = Choices[0];
    }

    public string What { get; }

    public bool CanStart { get; }

    public IReadOnlyList<PracticeChoice> Choices { get; } =
    [
        new(PracticeOrder.Shuffled, "All of them, shuffled"),
        new(PracticeOrder.OldestFirst, "All of them, oldest first"),
        new(PracticeOrder.NewestFirst, "All of them, newest first"),
        new(PracticeOrder.Handful, "A random handful"),
    ];

    public PracticeChoice Selected
    {
        get => _selected;
        set
        {
            // A list says null while it is being taken down.
            if (value is not null)
                SetField(ref _selected, value);
        }
    }

    public void Start() => _start(Selected.Order);

    public void Cancel() => _cancel();
}
