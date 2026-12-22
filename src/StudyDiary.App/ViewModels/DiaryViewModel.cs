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
    private readonly IDiaryKeeper _keeper;
    private readonly IFilePicker _files;

    private string _newTitle = "";
    private string _newBody = "";
    private string _newTags = "";
    private Entry? _selectedEntry;
    private Entry? _entryToDelete;
    private ReviewViewModel? _review;
    private EditViewModel? _edit;
    private TaggingViewModel? _tagging;
    private YourDataViewModel? _yourData;
    private string? _notice;

    private DiaryViewModel(
        IEntryStore store,
        TimeProvider clock,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        Random random,
        IDiaryKeeper keeper,
        IFilePicker files,
        string? notice,
        IEnumerable<Entry> newestFirst)
    {
        _store = store;
        _clock = clock;
        _scheduler = scheduler;
        _ladder = ladder;
        _random = random;
        _keeper = keeper;
        _files = files;
        _notice = notice;
        AutomaticBackup = new AutomaticBackupViewModel(keeper, files, clock);
        Entries = new ObservableCollection<Entry>(newestFirst);
    }

    /// <param name="notice">
    /// Something to say once about the diary just opened, or null.
    /// </param>
    public static async Task<DiaryViewModel> LoadAsync(
        IEntryStore store,
        TimeProvider clock,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        Random random,
        IDiaryKeeper keeper,
        IFilePicker files,
        string? notice = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(ladder);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);

        var entries = await store.GetAllAsync();
        return new DiaryViewModel(
            store, clock, scheduler, ladder, random, keeper, files, notice,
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

    /// <summary>The new entry's tags as typed, on one line.</summary>
    public string NewTags
    {
        get => _newTags;
        set => SetField(ref _newTags, value);
    }

    public bool CanAddEntry => !Entry.IsBlank(NewTitle, NewBody);

    // Bound to the Add button: it only awaits, so a failure reaches the
    // last-resort handler (ARCHITECTURE).
    public async void AddEntry() => await AddEntryAsync();

    public async Task AddEntryAsync()
    {
        var now = _clock.GetLocalNow();
        var entry = Entry.Create(NewTitle, NewBody, DateOnly.FromDateTime(now.DateTime), now);
        entry.SetTags(TagText.Read(NewTags));

        // Cleared before the save, so the button disables at once and a
        // double click cannot add the same entry twice.
        NewTitle = "";
        NewBody = "";
        NewTags = "";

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
            OnPropertyChanged(nameof(CanTagEntry));
            EntryToDelete = null;
            Tagging = null;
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
            if (!SetField(ref _entryToDelete, value))
                return;

            OnPropertyChanged(nameof(IsConfirmingDelete));
            OnPropertyChanged(nameof(CanChooseAction));
        }
    }

    public bool IsConfirmingDelete => EntryToDelete is not null;

    /// <summary>
    /// True while the selected entry's buttons show: neither the delete
    /// question nor the tags box has taken their place.
    /// </summary>
    public bool CanChooseAction => EntryToDelete is null && Tagging is null;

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
        RedrawRow(entry);
    }

    // An Entry announces no changes, so its row is replaced with itself to
    // be drawn again (ARCHITECTURE). The list may drop the selection with
    // the old row, so it is put back.
    private void RedrawRow(Entry entry)
    {
        var selected = SelectedEntry;
        Entries[Entries.IndexOf(entry)] = entry;
        SelectedEntry = selected;
    }

    // Tagging an entry

    public bool CanTagEntry => SelectedEntry is not null;

    /// <summary>
    /// The tags being changed under the list, or null (ARCHITECTURE).
    /// </summary>
    public TaggingViewModel? Tagging
    {
        get => _tagging;
        private set
        {
            if (SetField(ref _tagging, value))
                OnPropertyChanged(nameof(CanChooseAction));
        }
    }

    public void StartTagging()
    {
        var entry = SelectedEntry
            ?? throw new InvalidOperationException("No entry is selected to tag.");

        Tagging = new TaggingViewModel(entry, _store, finished: () => FinishTagging(entry));
    }

    private void FinishTagging(Entry entry)
    {
        Tagging = null;
        RedrawRow(entry);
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

    /// <summary>
    /// True while the list shows: not reviewing, editing or on "Your data".
    /// </summary>
    public bool IsBrowsing => Review is null && Edit is null && YourData is null;

    public void StartReview()
    {
        // The review can change the same entry's tags, which would leave a
        // box still open under the list showing the old ones.
        Tagging = null;

        Review = new ReviewViewModel(
            Entries, _store, _scheduler, _ladder, _clock, _random,
            tagged: RedrawRow,
            finished: () => Review = null);
    }
    // Keeping the diary safe

    public AutomaticBackupViewModel AutomaticBackup { get; }

    /// <summary>
    /// Something to say once about the diary just opened, or null.
    /// </summary>
    public string? Notice
    {
        get => _notice;
        private set => SetField(ref _notice, value);
    }

    public void DismissNotice() => Notice = null;

    /// <summary>
    /// The "Your data" screen, or null: another of the diary's alternatives,
    /// held like <see cref="Review"/> (ARCHITECTURE).
    /// </summary>
    public YourDataViewModel? YourData
    {
        get => _yourData;
        private set
        {
            if (SetField(ref _yourData, value))
                OnPropertyChanged(nameof(IsBrowsing));
        }
    }

    // Bound to the Your data button: it only awaits (ARCHITECTURE).
    public async void OpenYourData() => await OpenYourDataAsync();

    public async Task OpenYourDataAsync()
    {
        var yourData = new YourDataViewModel(
            _keeper, _files, _clock, AutomaticBackup,
            broughtBack: Show,
            finished: () => YourData = null);

        // Shown at once, and filled in as the copies are found.
        YourData = yourData;
        await yourData.LoadAsync();
    }

    // Puts an entry that came back where it would have been all along.
    private void Show(Entry entry)
    {
        var index = 0;
        while (index < Entries.Count && Entries[index].CreatedAt > entry.CreatedAt)
            index++;

        Entries.Insert(index, entry);
    }
}
