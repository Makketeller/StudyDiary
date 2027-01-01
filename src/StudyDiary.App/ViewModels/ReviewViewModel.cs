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
    // What a dance is for (DESIGN §10). Never shown.
    private const int SmallFeat = 10;
    private const int BigFeat = 20;

    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly IReviewScheduler _scheduler;
    private readonly LeitnerLadder _ladder;
    private readonly Random _random;
    private readonly string? _filter;
    private readonly Action _practise;

    // How many of the answers were before the latest place to stop.
    private int _answeredBefore;

    /// <param name="filter">What the entries were narrowed by, or null.</param>
    /// <param name="practise">Goes over to free practice.</param>
    internal ReviewViewModel(
        IReadOnlyCollection<Entry> entries,
        string? filter,
        IEntryStore store,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        TimeProvider clock,
        Random random,
        int size,
        Func<DateOnly, IReadOnlyList<DayLog>> logOf,
        ISources sources,
        Action<Entry> tagged,
        Action practise,
        Action finished)
        : base(store, clock, size, logOf, sources, tagged, finished)
    {
        _entries = entries;
        _scheduler = scheduler;
        _ladder = ladder;
        _random = random;
        _filter = filter;
        _practise = practise;

        Serve(DrawSession());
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

        // Box and history in one save, so a crash cannot part them.
        await Store.RecordReviewAsync(entry, record);
    }

    public override void KeepGoing()
    {
        _answeredBefore = Answered;
        Serve(DrawSession());
    }

    public override string? About => _filter;

    public override string EndHeading =>
        CanKeepGoing ? "A good place to stop"
        : _filter is null && Answered > 0 ? "That was everything"
        : _filter is null ? "Nothing is ready to review right now"
        : "Nothing here is ready right now";

    public override string EndText => CanKeepGoing
        ? "There is more ready if you feel like it. It will also still be there another day."
        : "Each entry comes back by itself when its time comes round. "
            + "Free practice is always open, and it never changes your schedule.";

    /// <summary>
    /// For each ten passed since the last stop, since a session can be of five or
    /// of thirty. From twenty on it is never the smaller dance again. Whether the
    /// entries were passed or failed makes no difference (DESIGN §5).
    /// </summary>
    public override DanceKind Dance =>
        !IsSessionOver || LatestAnswer is null ? DanceKind.None
        : !CanKeepGoing && _filter is null ? DanceKind.Finale
        // The end of a filter is a feat too: everything that was asked for,
        // though more may be ready beside it.
        : CanKeepGoing && !HasPassedATen ? DanceKind.None
        : Answered >= BigFeat ? DanceKind.Big
        : DanceKind.Small;

    private bool HasPassedATen => Answered / SmallFeat > _answeredBefore / SmallFeat;

    public override string KeepGoingText => "Keep going";

    public override bool OffersPractice =>
        IsSessionOver && !CanKeepGoing && _entries.Any(entry => entry.HasQuestion);

    public override void Practise() => _practise();

    private protected override bool HasMore() => ReadyEntries().Any();

    // DESIGN §4: the longest-ready half first, rounded up, the rest drawn at
    // random, then all of it shuffled so entries written together are not
    // served together.
    private Entry[] DrawSession()
    {
        var ready = ReadyEntries().ToArray();
        _random.Shuffle(ready); // a random draw for the rest, random ties for the half

        var longestReady = ready
            .OrderBy(entry => _scheduler.NextReviewOn(entry.ReviewState, _ladder))
            .Take((Size + 1) / 2)
            .ToArray();
        var session = longestReady
            .Concat(ready.Except(longestReady).Take(Size - longestReady.Length))
            .ToArray();

        _random.Shuffle(session);
        return session;
    }

    private IEnumerable<Entry> ReadyEntries()
    {
        var today = Today();
        return _entries.Where(entry =>
            entry.HasQuestion && _scheduler.IsReady(entry.ReviewState, today, _ladder));
    }
}
