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
/// A review session over the diary's ready entries: the one kind of session
/// that moves boxes (DESIGN §4).
/// </summary>
public sealed class ReviewViewModel : SessionViewModel
{
    // The first batch when more is ready than one session holds: starting is
    // the hard part, so it is made small (DESIGN §4). Never shown.
    private const int FirstBatch = 2;

    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly IReviewScheduler _scheduler;
    private readonly LeitnerLadder _ladder;
    private readonly Random _random;

    internal ReviewViewModel(
        IReadOnlyCollection<Entry> entries,
        IEntryStore store,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        TimeProvider clock,
        Random random,
        Action<Entry> tagged,
        Action finished)
        : base(store, clock, tagged, finished)
    {
        _entries = entries;
        _scheduler = scheduler;
        _ladder = ladder;
        _random = random;

        Serve(DrawSession(ReadyEntries().Count() > SessionCap ? FirstBatch : SessionCap));
    }

    public override async Task AnswerAsync(ReviewOutcome outcome)
    {
        var entry = CurrentEntry
            ?? throw new InvalidOperationException("No entry is on screen.");

        var today = Today();
        var before = entry.ReviewState;
        var after = _scheduler.Advance(before, outcome, today, _ladder);
        var record = new ReviewRecord(
            today, outcome, before.Box, after.Box, IsPractice: false);
        entry.ApplyReview(after);

        MoveOn(before, record,
            (outcome == ReviewOutcome.Pass ? "Passed. Back " : "Failed. Back ")
            + TimeText.Return(_ladder.IntervalForBox(after.Box)) + ".");

        // History first, so a crash between the two costs a review rather
        // than a record (ARCHITECTURE).
        await Store.AppendReviewAsync(entry.Id, record);
        await Store.UpdateAsync(entry);
    }

    public override void KeepGoing() => Serve(DrawSession(SessionCap));

    public override string EndHeading => CanKeepGoing
        ? "A good place to stop"
        : "Nothing is ready to review right now";

    public override string EndText => CanKeepGoing
        ? "There is more ready if you feel like it. It will also still be there another day."
        : "Each entry comes back by itself when its time comes round.";

    private protected override bool HasMore() => ReadyEntries().Any();

    // DESIGN §4: the longest-ready half first, rounded up, the rest drawn at
    // random, then all of it shuffled so entries written together are not
    // served together.
    private Entry[] DrawSession(int size)
    {
        var ready = ReadyEntries().ToArray();
        _random.Shuffle(ready); // a random draw for the rest, random ties for the half

        var longestReady = ready
            .OrderBy(entry => _scheduler.NextReviewOn(entry.ReviewState, _ladder))
            .Take((size + 1) / 2)
            .ToArray();
        var session = longestReady
            .Concat(ready.Except(longestReady).Take(size - longestReady.Length))
            .ToArray();

        _random.Shuffle(session);
        return session;
    }

    private IEnumerable<Entry> ReadyEntries()
    {
        var today = Today();
        return _entries.Where(entry => _scheduler.IsReady(entry.ReviewState, today, _ladder));
    }
}
