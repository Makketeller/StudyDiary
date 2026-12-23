// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using System.Collections.ObjectModel;
using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The "Your data" screen: where the diary is, and everything that keeps it
/// safe and moves it in and out (DESIGN §7).
/// </summary>
public sealed class YourDataViewModel : ViewModelBase
{
    private readonly IDiaryKeeper _keeper;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly ShownEntries? _shown;
    private readonly Action<Entry> _broughtBack;
    private readonly Action _finished;

    private IReadOnlyList<KeptFolder> _keptFolders = [];
    private LostEntryOffer? _selectedLostEntry;
    private string? _outMessage;
    private string? _lostMessage;
    private bool _isBusy;

    /// <param name="shown">
    /// What the diary's list is narrowed to, or null when it shows everything.
    /// </param>
    /// <param name="hasLog">Whether anything is in the daily log.</param>
    /// <param name="broughtBack">Told of each entry the diary holds again.</param>
    /// <param name="finished">Called when the user goes back to the diary.</param>
    public YourDataViewModel(
        IDiaryKeeper keeper,
        IFilePicker files,
        TimeProvider clock,
        AutomaticBackupViewModel automaticBackup,
        ShownEntries? shown,
        bool hasLog,
        Action<Entry> broughtBack,
        Action finished)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(automaticBackup);
        ArgumentNullException.ThrowIfNull(broughtBack);
        ArgumentNullException.ThrowIfNull(finished);

        _keeper = keeper;
        _files = files;
        _clock = clock;
        _shown = shown;
        _broughtBack = broughtBack;
        _finished = finished;

        HasLog = hasLog;
        AutomaticBackup = automaticBackup;
        Copies = new CopiesViewModel(keeper, files, clock, keeper.DiaryName);
        Copies.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(CopiesViewModel.Selected))
                ForgetLostEntries();
        };
    }

    public AutomaticBackupViewModel AutomaticBackup { get; }

    public CopiesViewModel Copies { get; }

    public string Folder => _keeper.DiaryFolder;

    public IReadOnlyList<KeptFolder> KeptFolders
    {
        get => _keptFolders;
        private set => SetField(ref _keptFolders, value);
    }

    public bool CanAct => !_isBusy;

    /// <summary>
    /// How the last backup, export or look at a folder went, or null.
    /// </summary>
    public string? OutMessage
    {
        get => _outMessage;
        private set => SetField(ref _outMessage, value);
    }

    /// <summary>Fills in what has to be looked up on disk.</summary>
    public async Task LoadAsync()
    {
        await Copies.LoadAsync();
        KeptFolders = await _keeper.MeasureKeptFoldersAsync();
    }

    public void Finish() => _finished();

    // The folder for automatic backups. Its backups join the copies to
    // choose from, so choosing the old folder is all it takes to find them
    // after a lost disk.

    public async void ChooseBackupFolder() => await ChooseBackupFolderAsync();

    public async Task ChooseBackupFolderAsync()
    {
        await AutomaticBackup.ChooseFolderAsync();
        await Copies.LoadAsync();
    }

    public async void TurnOffBackups() => await TurnOffBackupsAsync();

    public async Task TurnOffBackupsAsync()
    {
        await AutomaticBackup.TurnOffAsync();
        await Copies.LoadAsync();
    }

    // Getting the diary out

    public async void RevealFolder() => await RevealFolderAsync();

    public async Task RevealFolderAsync()
    {
        OutMessage = await _files.OpenFolderAsync(Folder)
            ? null
            : $"The folder couldn't be opened from here. It is {Folder}.";
    }

    public async void BackUp() => await BackUpAsync();

    public async Task BackUpAsync()
    {
        var day = _clock.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (await _files.ChooseWhereToSaveBackupAsync($"StudyDiary {day}.zip") is not { } file)
            return;

        await WhileBusyAsync(
            async () =>
            {
                await _keeper.BackUpAsync(file);
                OutMessage = $"Your diary is backed up in {file}.";
            },
            failure => OutMessage = $"The backup didn't work. {failure}");
    }

    /// <summary>
    /// The diary's filter in words while there is one, or null: the export can
    /// then be of only what it shows (DESIGN §7).
    /// </summary>
    public string? Filter => _shown?.Filter;

    public async void Export() => await ExportAsync();

    public Task ExportAsync() => ExportAsync(only: null);

    public async void ExportShown() => await ExportShownAsync();

    public Task ExportShownAsync() => ExportAsync(only: _shown?.Ids
        ?? throw new InvalidOperationException("The diary's list is not filtered."));

    private async Task ExportAsync(IReadOnlySet<Guid>? only)
    {
        if (await _files.ChooseFolderAsync("Choose where to put the text files") is not { } folder)
            return;

        await WhileBusyAsync(
            async () => OutMessage =
                $"Your entries are text files in {await _keeper.ExportAsync(folder, only)}.",
            failure => OutMessage = $"The export didn't work. {failure}");
    }

    /// <summary>
    /// True when there is a daily log to export. It has a button of its own,
    /// so a folder of entries never holds a journal by mistake (DESIGN §7).
    /// </summary>
    public bool HasLog { get; }

    public async void ExportLog() => await ExportLogAsync();

    public async Task ExportLogAsync()
    {
        if (await _files.ChooseFolderAsync("Choose where to put the text files") is not { } folder)
            return;

        await WhileBusyAsync(
            async () => OutMessage =
                $"Your daily log is text files in {await _keeper.ExportLogAsync(folder)}.",
            failure => OutMessage = $"The export didn't work. {failure}");
    }

    // Bringing back an entry

    public ObservableCollection<LostEntryOffer> LostEntries { get; } = [];

    public LostEntryOffer? SelectedLostEntry
    {
        get => _selectedLostEntry;
        set
        {
            if (SetField(ref _selectedLostEntry, value))
                OnPropertyChanged(nameof(CanBringBack));
        }
    }

    public bool CanBringBack => SelectedLostEntry is not null && !_isBusy;

    /// <summary>What a look through a copy found, or null.</summary>
    public string? LostMessage
    {
        get => _lostMessage;
        private set => SetField(ref _lostMessage, value);
    }

    public async void FindLostEntries() => await FindLostEntriesAsync();

    public async Task FindLostEntriesAsync()
    {
        var copy = Copies.Selected
            ?? throw new InvalidOperationException("No copy is selected.");

        ForgetLostEntries();
        await WhileBusyAsync(
            async () =>
            {
                var problem = CopiesViewModel.ProblemWith(await _keeper.CheckAsync(copy.Copy));
                if (problem is not null)
                {
                    LostMessage = problem;
                    return;
                }

                foreach (var lost in await _keeper.FindLostEntriesAsync(copy.Copy))
                    LostEntries.Add(lost);

                LostMessage = LostEntries.Count == 0
                    ? $"Every entry in the copy from {copy.When} is still in your diary."
                    : $"In the copy from {copy.When}, and no longer in your diary:";
            },
            failure => LostMessage = $"The copy couldn't be read. {failure}");
    }

    public async void BringBack() => await BringBackAsync();

    public async Task BringBackAsync()
    {
        var lost = SelectedLostEntry
            ?? throw new InvalidOperationException("No entry is selected to bring back.");

        // Taken off the list before the save, so a double click cannot bring
        // it back twice. A save that fails here is a failed save like any
        // other, and is not caught (ARCHITECTURE).
        SelectedLostEntry = null;
        LostEntries.Remove(lost);
        LostMessage = "It is back in your diary, with its review history.";

        await lost.BringBack();
        _broughtBack(lost.Entry);
    }

    private void ForgetLostEntries()
    {
        LostEntries.Clear();
        LostMessage = null;
    }

    private async Task WhileBusyAsync(Func<Task> action, Action<string> sayWhatFailed)
    {
        SetBusy(true);
        try
        {
            await action();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            sayWhatFailed($"{e.Message} Your diary itself is unchanged.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        OnPropertyChanged(nameof(CanAct));
        OnPropertyChanged(nameof(CanBringBack));
    }
}
