// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Free practice: any entries, ready or not. It is handed no scheduler and no
/// ladder, so it has no way to move a box (DESIGN §4). An answer is recorded
/// and that is all.
/// </summary>
public sealed class PracticeViewModel : SessionViewModel
{
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly PracticeOrder _order;
    private readonly Random _random;

    /// <param name="filter">What the entries were narrowed by, or null.</param>
    internal PracticeViewModel(
        IReadOnlyCollection<Entry> entries,
        PracticeOrder order,
        string? filter,
        IEntryStore store,
        TimeProvider clock,
        Random random,
        int size,
        Func<DateOnly, IReadOnlyList<DayLog>> logOf,
        ISources sources,
        Action<Entry> tagged,
        Action finished)
        : base(store, clock, size, logOf, sources, tagged, finished)
    {
        _entries = [.. entries.Where(entry => entry.HasQuestion)];
        _order = order;
        _random = random;
        About = filter is null ? "Free practice" : $"Free practice. {filter}";

        KeepGoing();
    }

    public override string About { get; }

    public override string EndHeading => _order == PracticeOrder.Handful
        ? "That was a handful"
        : "That was all of them";

    public override string EndText =>
        "Practice never changes when an entry comes back.";

    public override string KeepGoingText => _order == PracticeOrder.Handful
        ? "Another handful"
        : "Once more";

    public override async Task AnswerAsync(ReviewOutcome outcome)
    {
        var entry = CurrentEntry
            ?? throw new InvalidOperationException("No entry is on screen.");

        var state = entry.ReviewState;
        var record = new ReviewRecord(Today(), outcome, state.Box, state.Box, IsPractice: true);

        MoveOn(state, record, outcome == ReviewOutcome.Pass
            ? "Passed, as practice only."
            : "Failed, as practice only.");

        // The record and nothing else: the entry itself is as it was.
        await Store.AppendReviewAsync(entry.Id, record);
    }

    public override void KeepGoing() => Serve(_order switch
    {
        PracticeOrder.Shuffled => Shuffled(),
        PracticeOrder.OldestFirst => _entries.OrderBy(entry => entry.CreatedAt),
        PracticeOrder.NewestFirst => _entries.OrderByDescending(entry => entry.CreatedAt),
        PracticeOrder.Handful => Shuffled().Take(Size),
        _ => throw new InvalidOperationException($"Unknown practice order: {_order}."),
    });

    private protected override bool HasMore() => _entries.Count > 0;

    private Entry[] Shuffled()
    {
        var entries = _entries.ToArray();
        _random.Shuffle(entries);
        return entries;
    }
}
