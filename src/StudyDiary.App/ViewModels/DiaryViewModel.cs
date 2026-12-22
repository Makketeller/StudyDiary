// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.ObjectModel;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The open diary: its entries, newest first. Made only by
/// <see cref="LoadAsync"/>, so no half-loaded diary can exist.
/// </summary>
public sealed class DiaryViewModel : ViewModelBase
{
    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly IReviewScheduler _scheduler;
    private readonly LeitnerLadder _ladder;
    private readonly Random _random;

    private string _newTitle = "";
    private string _newBody = "";
    private Entry? _selectedEntry;
    private Entry? _entryToDelete;
    private ReviewViewModel? _review;
    private EditViewModel? _edit;

    private DiaryViewModel(
        IEntryStore store,
        TimeProvider clock,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        Random random,
        IEnumerable<Entry> newestFirst)
    {
        _store = store;
        _clock = clock;
        _scheduler = scheduler;
        _ladder = ladder;
        _random = random;
        Entries = new ObservableCollection<Entry>(newestFirst);
    }

    public static async Task<DiaryViewModel> LoadAsync(
        IEntryStore store,
        TimeProvider clock,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(ladder);
        ArgumentNullException.ThrowIfNull(random);

        var entries = await store.GetAllAsync();
        return new DiaryViewModel(
            store, clock, scheduler, ladder, random,
            entries.OrderByDescending(entry => entry.CreatedAt));
    }

    public ObservableCollection<Entry> Entries { get; }

    // Adding an entry

    public string NewTitle
    {
        get => _newTitle;
        set
        {
            if (SetField(ref _newTitle, value))
                OnPropertyChanged(nameof(CanAddEntry));
        }
    }

    public string NewBody
    {
        get => _newBody;
        set
        {
            if (SetField(ref _newBody, value))
                OnPropertyChanged(nameof(CanAddEntry));
        }
    }

    public bool CanAddEntry => !Entry.IsBlank(NewTitle, NewBody);

    // Bound to the Add button: it only awaits, so a failure reaches the
    // last-resort handler (ARCHITECTURE).
    public async void AddEntry() => await AddEntryAsync();

    public async Task AddEntryAsync()
    {
        var now = _clock.GetLocalNow();
        var entry = Entry.Create(NewTitle, NewBody, DateOnly.FromDateTime(now.DateTime), now);

        // Cleared before the save, so the button disables at once and a
        // double click cannot add the same entry twice.
        NewTitle = "";
        NewBody = "";

        await _store.AddAsync(entry);
        Entries.Insert(0, entry);
    }

    // Selecting an entry, and deleting it

    public Entry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (!SetField(ref _selectedEntry, value))
                return;

            OnPropertyChanged(nameof(CanDeleteEntry));
            OnPropertyChanged(nameof(CanEditEntry));
            EntryToDelete = null;
        }
    }

    public bool CanDeleteEntry => SelectedEntry is not null;

    /// <summary>
    /// The entry the delete question is about, or null when none is asked:
    /// the answer deletes exactly this one (ARCHITECTURE).
    /// </summary>
    public Entry? EntryToDelete
    {
        get => _entryToDelete;
        private set
        {
            if (SetField(ref _entryToDelete, value))
                OnPropertyChanged(nameof(IsConfirmingDelete));
        }
    }

    public bool IsConfirmingDelete => EntryToDelete is not null;

    public void AskToDeleteEntry() => EntryToDelete = SelectedEntry;

    public void CancelDelete() => EntryToDelete = null;

    // Bound to the question's Delete button: it only awaits (ARCHITECTURE).
    public async void DeleteEntry() => await DeleteEntryAsync();

    public async Task DeleteEntryAsync()
    {
        var entry = EntryToDelete
            ?? throw new InvalidOperationException("No entry is waiting to be deleted.");

        // Cleared before the save, like adding: a double click finds no
        // question left to answer.
        EntryToDelete = null;
        SelectedEntry = null;

        await _store.DeleteAsync(entry.Id);
        Entries.Remove(entry);
    }

    // Editing an entry

    public bool CanEditEntry => SelectedEntry is not null;

    /// <summary>
    /// The edit in progress, or null: another of the diary's alternatives,
    /// held like <see cref="Review"/> (ARCHITECTURE).
    /// </summary>
    public EditViewModel? Edit
    {
        get => _edit;
        private set
        {
            if (SetField(ref _edit, value))
                OnPropertyChanged(nameof(IsBrowsing));
        }
    }

    public void StartEdit()
    {
        var entry = SelectedEntry
            ?? throw new InvalidOperationException("No entry is selected to edit.");

        Edit = new EditViewModel(entry, _store, _clock, finished: () => FinishEdit(entry));
    }

    private void FinishEdit(Entry entry)
    {
        Edit = null;

        // An Entry announces no changes, so its row is replaced with itself
        // to be drawn again (ARCHITECTURE). The list may drop the selection
        // with the old row, so it is put back.
        Entries[Entries.IndexOf(entry)] = entry;
        SelectedEntry = entry;
    }

    // Reviewing

    /// <summary>
    /// The review in progress, or null while browsing: the diary's own
    /// alternatives, held as one property (ARCHITECTURE).
    /// </summary>
    public ReviewViewModel? Review
    {
        get => _review;
        private set
        {
            if (SetField(ref _review, value))
                OnPropertyChanged(nameof(IsBrowsing));
        }
    }

    /// <summary>True while the list shows: neither reviewing nor editing.</summary>
    public bool IsBrowsing => Review is null && Edit is null;

    public void StartReview() =>
        Review = new ReviewViewModel(
            Entries, _store, _scheduler, _ladder, _clock, _random,
            finished: () => Review = null);
}
