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
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;


/// <summary>
/// A review session over the diary's ready entries: prompt, reveal, pass
/// or fail, undo, and never a count (DESIGN §4, §5). Made by the diary, which
/// learns through <c>tagged</c> that an entry's tags may have changed, and
/// through <c>finished</c> that the user is done for now.
/// </summary>
public sealed class ReviewViewModel : ViewModelBase
{
    // DESIGN §4: the most a session serves, and the share of it that goes
    // to the entries ready longest (half, rounded up). Neither is shown.
    private const int SessionCap = 10;
    private const int LongestReadyShare = (SessionCap + 1) / 2;

    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly IEntryStore _store;
    private readonly IReviewScheduler _scheduler;
    private readonly LeitnerLadder _ladder;
    private readonly TimeProvider _clock;
    private readonly Random _random;
    private readonly Action<Entry> _tagged;
    private readonly Action _finished;

    // What is still to come, the next one on top: undo puts one back there.
    private readonly Stack<Entry> _session = new();

    // The latest answer while it can be undone, with the state it replaced.
    private sealed record Undoable(Entry Entry, ReviewState Before, ReviewRecord Record);

    private Entry? _currentEntry;
    private bool _isRevealed;
    private bool _canKeepGoing;
    private TaggingViewModel? _tagging;
    private Undoable? _latest;
    private string? _latestAnswer;

    internal ReviewViewModel(
        IReadOnlyCollection<Entry> entries,
        IEntryStore store,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        TimeProvider clock,
        Random random,
        Action<Entry> tagged,
        Action finished)
    {
        _entries = entries;
        _store = store;
        _scheduler = scheduler;
        _ladder = ladder;
        _clock = clock;
        _random = random;
        _tagged = tagged;
        _finished = finished;

        StartSession();
    }


    public Entry? CurrentEntry
    {
        get => _currentEntry;
        private set
        {
            if (!SetField(ref _currentEntry, value))
                return;

            OnPropertyChanged(nameof(IsSessionOver));
            OnPropertyChanged(nameof(WrittenOn));
            OnPropertyChanged(nameof(Prompt));
            OnPropertyChanged(nameof(Answer));
            OnPropertyChanged(nameof(Tags));
            AnnounceWhatCanBeDone();
        }
    }

    public bool IsSessionOver => CurrentEntry is null;

    /// <summary>
    /// The day over the question, as the diary's page has it. Null when the
    /// day is the question.
    /// </summary>
    public string? WrittenOn => CurrentEntry is null || !HasTitle(CurrentEntry)
        ? null
        : $"You wrote this on {TimeText.Day(CurrentEntry.CreatedOn)}";

    /// <summary>
    /// The title, or for an entry without one the day it was written: it is
    /// then a Note, recalled as a gist (DESIGN §2).
    /// </summary>
    public string Prompt
    {
        get
        {
            if (CurrentEntry is null)
                return "";

            return HasTitle(CurrentEntry)
                ? CurrentEntry.Title
                : $"What did you write on {TimeText.Day(CurrentEntry.CreatedOn)}?";
        }
    }

    private static bool HasTitle(Entry entry) => !string.IsNullOrWhiteSpace(entry.Title);

    public string Answer => CurrentEntry?.Body ?? "";

    /// <summary>Shown with the answer: before it, a tag is a hint (DESIGN §10).</summary>
    public ImmutableArray<Tag> Tags => CurrentEntry?.Tags ?? [];

    public bool IsRevealed
    {
        get => _isRevealed;
        private set
        {
            if (SetField(ref _isRevealed, value))
                AnnounceWhatCanBeDone();
        }
    }

    // What the buttons and keys may do now. Keys arrive whatever is on
    // screen, so each is checked against these.

    public bool CanReveal => CurrentEntry is not null && !IsRevealed;

    public bool CanAnswer => CurrentEntry is not null && IsRevealed && !IsTagging;

    public bool CanUndo => LatestAnswer is not null && !IsTagging;

    public bool CanFinish => !IsTagging;

    private void AnnounceWhatCanBeDone()
    {
        OnPropertyChanged(nameof(CanReveal));
        OnPropertyChanged(nameof(CanAnswer));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanFinish));
    }

    /// <summary>True once a session is over while something is still ready.</summary>
    public bool CanKeepGoing
    {
        get => _canKeepGoing;
        private set => SetField(ref _canKeepGoing, value);
    }

    public void Reveal() => IsRevealed = true;

    // Tagging the entry on screen. It never touches the session, so the
    // review carries on where it was.

    /// <summary>
    /// The tags being changed, or null. While they are, the view offers no
    /// other button, so an answer can't drop a half-typed tag (ARCHITECTURE).
    /// </summary>
    public TaggingViewModel? Tagging
    {
        get => _tagging;
        private set
        {
            if (SetField(ref _tagging, value))
            {
                OnPropertyChanged(nameof(IsTagging));
                AnnounceWhatCanBeDone();
            }
        }
    }

    public bool IsTagging => Tagging is not null;

    public void StartTagging()
    {
        var entry = CurrentEntry
            ?? throw new InvalidOperationException("No entry is being reviewed.");

        Tagging = new TaggingViewModel(entry, _store, finished: () => FinishTagging(entry));
    }

    private void FinishTagging(Entry entry)
    {
        Tagging = null;
        OnPropertyChanged(nameof(Tags));
        _tagged(entry);
    }

    // Bound to the Pass and Fail buttons: each only awaits (ARCHITECTURE).
    public async void Pass() => await AnswerAsync(ReviewOutcome.Pass);

    public async void Fail() => await AnswerAsync(ReviewOutcome.Fail);

    public async Task AnswerAsync(ReviewOutcome outcome)
    {
        var entry = CurrentEntry
            ?? throw new InvalidOperationException("No entry is being reviewed.");

        var today = Today();
        var before = entry.ReviewState;
        var after = _scheduler.Advance(before, outcome, today, _ladder);
        var record = new ReviewRecord(
            today, outcome, before.Box, after.Box, IsPractice: false);
        entry.ApplyReview(after);

        // Moved on before the saves, like adding and deleting: a second
        // click lands on the next entry, never on this one again.
        ShowNext();
        _latest = new Undoable(entry, before, record);
        LatestAnswer = (outcome == ReviewOutcome.Pass ? "Passed. Back " : "Failed. Back ")
            + TimeText.Return(_ladder.IntervalForBox(after.Box)) + ".";

        // History first, so a crash between the two costs a review rather
        // than a record (ARCHITECTURE).
        await _store.AppendReviewAsync(entry.Id, record);
        await _store.UpdateAsync(entry);
    }

    // Taking back the latest answer (DESIGN §4)

    /// <summary>
    /// What the latest answer did, such as "Passed. Back in a week.", or null
    /// when there is none to undo.
    /// </summary>
    public string? LatestAnswer
    {
        get => _latestAnswer;
        private set
        {
            SetField(ref _latestAnswer, value);
            OnPropertyChanged(nameof(CanUndo));
        }
    }

    // Bound to the Undo button: it only awaits (ARCHITECTURE).
    public async void Undo() => await UndoAsync();

    public async Task UndoAsync()
    {
        var latest = _latest
            ?? throw new InvalidOperationException("No answer is waiting to be undone.");

        // Gone before the save, like every button here: a second press finds
        // nothing left to undo.
        _latest = null;
        LatestAnswer = null;

        if (CurrentEntry is not null)
            _session.Push(CurrentEntry);

        // Only the box goes back: tags given since the answer stay.
        latest.Entry.ApplyReview(latest.Before);
        CanKeepGoing = false;
        CurrentEntry = latest.Entry;
        IsRevealed = true;

        // Box and history in one save, so a crash cannot part them.
        await _store.UndoReviewAsync(latest.Entry, latest.Record);
    }

    public void KeepGoing() => StartSession();

    // Done for now: records nothing, and nothing notices (DESIGN §4).
    public void Finish() => _finished();

    private void StartSession()
    {
        _session.Clear();
        foreach (var entry in ServeSession())
            _session.Push(entry);

        ShowNext();
    }

    private void ShowNext()
    {
        IsRevealed = false;
        CurrentEntry = _session.TryPop(out var next) ? next : null;
        CanKeepGoing = CurrentEntry is null && ReadyEntries().Any();
    }

    // DESIGN §4: the longest-ready half first, the rest drawn at random,
    // then all of it shuffled so entries written together are not served
    // together.
    private Entry[] ServeSession()
    {
        var ready = ReadyEntries().ToArray();
        _random.Shuffle(ready); // a random draw for the rest, random ties for the half

        var longestReady = ready
            .OrderBy(entry => _scheduler.NextReviewOn(entry.ReviewState, _ladder))
            .Take(LongestReadyShare)
            .ToArray();
        var session = longestReady
            .Concat(ready.Except(longestReady).Take(SessionCap - longestReady.Length))
            .ToArray();

        _random.Shuffle(session);
        return session;
    }

    private IEnumerable<Entry> ReadyEntries()
    {
        var today = Today();
        return _entries.Where(entry =>  _scheduler.IsReady(entry.ReviewState, today, _ladder));
    }


    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
}
