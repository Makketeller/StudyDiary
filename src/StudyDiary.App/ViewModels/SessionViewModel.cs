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
/// Entries served one at a time: prompt, reveal, pass or fail, undo, and never
/// a count (DESIGN §4, §5). What serves them and what an answer means is up to
/// a review or free practice. Made by the diary, which learns through
/// <c>tagged</c> that an entry's tags may have changed, and through
/// <c>finished</c> that the user is done for now.
/// </summary>
public abstract class SessionViewModel : ViewModelBase
{
    private readonly TimeProvider _clock;
    private readonly Func<DateOnly, IReadOnlyList<DayLog>> _logOf;
    private readonly ISources _sources;
    private readonly Action<Entry> _tagged;
    private readonly Action _finished;

    // What is still to come, the next one on top: undo puts one back there.
    private readonly Stack<Entry> _session = new();

    // The latest answer while it can be undone, with the state it replaced.
    private sealed record Undoable(Entry Entry, ReviewState Before, ReviewRecord Record);

    private Entry? _currentEntry;
    private bool _isRevealed;
    private bool _isLogOpen;
    private bool _canKeepGoing;
    private TaggingViewModel? _tagging;
    private Undoable? _latest;
    private string? _latestAnswer;
    private string? _sourceProblem;

    /// <param name="size">The most it serves at a time.</param>
    /// <param name="logOf">What the daily log holds for a day.</param>
    /// <param name="sources">Where entries came from.</param>
    private protected SessionViewModel(
        IEntryStore store,
        TimeProvider clock,
        int size,
        Func<DateOnly, IReadOnlyList<DayLog>> logOf,
        ISources sources,
        Action<Entry> tagged,
        Action finished)
    {
        Store = store;
        Size = size;
        _clock = clock;
        _logOf = logOf;
        _sources = sources;
        _tagged = tagged;
        _finished = finished;
    }

    private protected IEntryStore Store { get; }

    /// <summary>
    /// The most it serves before it offers a place to stop. Never shown in it
    /// (DESIGN §4).
    /// </summary>
    private protected int Size { get; }

    /// <summary>
    /// How many answers it has had, without one that was undone. Never shown
    /// (DESIGN §5).
    /// </summary>
    private protected int Answered { get; private set; }

    /// <summary>
    /// What this session is, over the question, or null for the ordinary one:
    /// a review of everything.
    /// </summary>
    public abstract string? About { get; }

    public Entry? CurrentEntry
    {
        get => _currentEntry;
        private set
        {
            if (!SetField(ref _currentEntry, value))
                return;

            // Undo goes from one answer straight to another, and the log that
            // was open belonged to the first.
            IsLogOpen = false;
            SourceProblem = null;

            OnPropertyChanged(nameof(IsSessionOver));
            OnPropertyChanged(nameof(WrittenOn));
            OnPropertyChanged(nameof(Prompt));
            OnPropertyChanged(nameof(Answer));
            OnPropertyChanged(nameof(HiddenFigures));
            OnPropertyChanged(nameof(Tags));
            OnPropertyChanged(nameof(Source));
            AnnounceWhatCanBeDone();
        }
    }

    public bool IsSessionOver => CurrentEntry is null;

    /// <summary>The day over the question, as the diary's page has it.</summary>
    public string? WrittenOn => CurrentEntry is null
        ? null
        : $"You wrote this on {TimeText.Day(CurrentEntry.CreatedOn)}";

    /// <summary>
    /// The title. Figures with parts hidden and no words beside them ask for
    /// those (DESIGN §9).
    /// </summary>
    public string Prompt => CurrentEntry is not { Title: var title } ? ""
        : MarkdownReader.HasOnlyHiddenParts(title) ? $"What is hidden here?\n\n{title}"
        : title;

    // Figures with parts hidden. Those in the answer are part of the question,
    // covered, and in their own place once the answer shows (DESIGN §9).

    /// <summary>
    /// The figures of the answer that show with the question, as a text to
    /// draw, or empty.
    /// </summary>
    public string HiddenFigures => string.Join("\n\n", MarkdownReader.FiguresWithHiddenParts(Answer)
        .Select(figure => Formatting.ImageReference(figure.Label, figure.Name, figure.Hidden)));

    /// <summary>True while a figure on screen has parts covered.</summary>
    public bool HasCoveredParts => CanReveal
        && (HiddenFigures != "" || MarkdownReader.FiguresWithHiddenParts(CurrentEntry!.Title).Any());

    /// <summary>
    /// Whether to say that the answer is covered: not when all of it is under
    /// the covers on the figure.
    /// </summary>
    public bool HasCoveredAnswer => CanReveal && !(HasCoveredParts && !MarkdownReader.HasMoreThanHiddenParts(Answer));

    public IAttachments Attachments => Store.Attachments;

    /// <summary>How large the entry is shown, as on the diary's page.</summary>
    public ZoomViewModel Zoom { get; internal init; } = new("page", keeper: null);

    public string Answer => CurrentEntry?.Body ?? "";

    /// <summary>Shown with the answer: before it, a tag is a hint (DESIGN §10).</summary>
    public ImmutableArray<Tag> Tags => CurrentEntry?.Tags ?? [];

    /// <summary>
    /// Where the entry came from, or null. Shown with the answer, like the tags
    /// (DESIGN §9).
    /// </summary>
    public SourceNote? Source => CurrentEntry is null ? null : _sources.NoteOf(CurrentEntry);

    /// <summary>Why the paper could not be opened, or null.</summary>
    public string? SourceProblem
    {
        get => _sourceProblem;
        private set => SetField(ref _sourceProblem, value);
    }

    // Bound to the source under the answer: it only awaits (ARCHITECTURE).
    public async void OpenSource() => await OpenSourceAsync();

    /// <summary>
    /// Opens the paper itself, beside the session, which carries on.
    /// </summary>
    public async Task OpenSourceAsync()
    {
        if (IsRevealed && Source is { Paper: { } paper, HasPdf: true })
            SourceProblem = await _sources.OpenPdfAsync(paper, CurrentEntry!.Source!.Page);
    }

    public bool IsRevealed
    {
        get => _isRevealed;
        private set
        {
            if (!SetField(ref _isRevealed, value))
                return;

            IsLogOpen = false;
            AnnounceWhatCanBeDone();
        }
    }

    // What the buttons and keys may do now. Keys arrive whatever is on
    // screen, so each is checked against these.

    public bool CanReveal => CurrentEntry is not null && !IsRevealed;

    public bool CanAnswer => CurrentEntry is not null && IsRevealed && !IsTagging;

    public bool CanUndo => LatestAnswer is not null && !IsTagging;

    public bool CanFinish => !IsTagging;

    public bool CanToggleLog => HasLog && !IsTagging;

    private void AnnounceWhatCanBeDone()
    {
        OnPropertyChanged(nameof(CanReveal));
        OnPropertyChanged(nameof(HasCoveredParts));
        OnPropertyChanged(nameof(HasCoveredAnswer));
        OnPropertyChanged(nameof(CanAnswer));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanFinish));
        OnPropertyChanged(nameof(HasLog));
        OnPropertyChanged(nameof(CanToggleLog));
    }

    /// <summary>True once a session is over while there is more to serve.</summary>
    public bool CanKeepGoing
    {
        get => _canKeepGoing;
        private set
        {
            SetField(ref _canKeepGoing, value);
            OnPropertyChanged(nameof(EndHeading));
            OnPropertyChanged(nameof(EndText));
            OnPropertyChanged(nameof(OffersPractice));
        }
    }

    // What the end of a session says. A finish line, with more on offer when
    // there is more, and never how much (DESIGN §4).

    public abstract string EndHeading { get; }

    public abstract string EndText { get; }

    /// <summary>
    /// Off again after a session, whatever the answers were (DESIGN §5), and
    /// asleep when there was nothing to ask.
    /// </summary>
    public PuffPose EndPose => LatestAnswer is null ? PuffPose.Asleep : PuffPose.TakingOff;

    /// <summary>How the bird dances there. Only for a review (DESIGN §10).</summary>
    public virtual DanceKind Dance => DanceKind.None;

    public abstract string KeepGoingText { get; }

    /// <summary>True when free practice is the next thing to offer.</summary>
    public virtual bool OffersPractice => false;

    public virtual void Practise() =>
        throw new InvalidOperationException("This session does not offer practice.");

    public void Reveal() => IsRevealed = true;

    // The daily log of the day the entry was written (DESIGN §8). Only once
    // the answer shows: what was written that day can give it away.

    public bool HasLog => IsRevealed && CurrentEntry is not null && LogOfTheDay.Count > 0;

    /// <summary>Closed again for every entry: it is there when asked for.</summary>
    public bool IsLogOpen
    {
        get => _isLogOpen;
        private set
        {
            if (SetField(ref _isLogOpen, value))
                OnPropertyChanged(nameof(ShownLog));
        }
    }

    /// <summary>The posts on screen, in the order written. Empty while closed.</summary>
    public ImmutableArray<LogPostText> ShownLog =>
        IsLogOpen ? [.. LogOfTheDay.Select(post => new LogPostText(post))] : [];

    public void ToggleLog() => IsLogOpen = CanToggleLog && !IsLogOpen;

    private IReadOnlyList<DayLog> LogOfTheDay => _logOf(CurrentEntry!.CreatedOn);

    // Tagging the entry on screen. It never touches the session, which
    // carries on where it was.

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
            ?? throw new InvalidOperationException("No entry is on screen.");

        Tagging = new TaggingViewModel(entry, Store, finished: () => FinishTagging(entry));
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

    public abstract Task AnswerAsync(ReviewOutcome outcome);

    /// <summary>
    /// Moves on from the entry on screen, whose answer can now be undone.
    /// Called before the saves, like adding and deleting: a second click lands
    /// on the next entry, never on this one again.
    /// </summary>
    private protected void MoveOn(ReviewState before, ReviewRecord record, string whatItDid)
    {
        var entry = CurrentEntry!;
        Answered++;
        ShowNext();
        _latest = new Undoable(entry, before, record);
        LatestAnswer = whatItDid;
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
            OnPropertyChanged(nameof(EndPose));
            OnPropertyChanged(nameof(Dance));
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
        Answered--;

        if (CurrentEntry is not null)
            _session.Push(CurrentEntry);

        // Only the box goes back: tags given since the answer stay.
        latest.Entry.ApplyReview(latest.Before);
        CanKeepGoing = false;
        CurrentEntry = latest.Entry;
        IsRevealed = true;

        // Box and history in one save, so a crash cannot part them.
        await Store.UndoReviewAsync(latest.Entry, latest.Record);
    }

    public abstract void KeepGoing();

    // Done for now: records nothing, and nothing notices (DESIGN §4).
    public void Finish() => _finished();

    private protected void Serve(IEnumerable<Entry> entries)
    {
        _session.Clear();
        foreach (var entry in entries.Reverse())
            _session.Push(entry);

        ShowNext();
    }

    private void ShowNext()
    {
        IsRevealed = false;
        CurrentEntry = _session.TryPop(out var next) ? next : null;
        CanKeepGoing = CurrentEntry is null && HasMore();
    }

    /// <summary>Whether <see cref="KeepGoing"/> would serve anything.</summary>
    private protected abstract bool HasMore();

    private protected DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
}
