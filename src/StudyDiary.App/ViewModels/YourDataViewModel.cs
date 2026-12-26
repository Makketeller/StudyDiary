// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The "Your data" page: whether the diary is backed up, and the way to
/// everything else that keeps it safe and moves it in and out (DESIGN §7). One
/// part is open at a time, in place of the overview.
/// </summary>
public sealed class YourDataViewModel : ViewModelBase
{
    private readonly IDiaryKeeper _keeper;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly Func<ShownEntries?> _findShown;
    private readonly Func<bool> _hasLog;
    private readonly Action<LostEntryOffer> _broughtBack;

    private Part _part;
    private ShownEntries? _shown;
    private LostEntriesViewModel? _lostEntries;
    private IReadOnlyList<KeptFolder> _keptFolders = [];
    private string? _outMessage;
    private bool _isBusy;

    /// <param name="shown">
    /// What the diary's list is narrowed to, or null when it shows everything.
    /// </param>
    /// <param name="hasLog">Whether anything is in the daily log.</param>
    /// <param name="broughtBack">Told of each entry the diary holds again.</param>
    public YourDataViewModel(
        IDiaryKeeper keeper,
        IFilePicker files,
        TimeProvider clock,
        AutomaticBackupViewModel automaticBackup,
        Func<ShownEntries?> shown,
        Func<bool> hasLog,
        Action<LostEntryOffer> broughtBack)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(automaticBackup);
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(hasLog);
        ArgumentNullException.ThrowIfNull(broughtBack);

        _keeper = keeper;
        _files = files;
        _clock = clock;
        _findShown = shown;
        _hasLog = hasLog;
        _broughtBack = broughtBack;

        AutomaticBackup = automaticBackup;
        Copies = new CopiesViewModel(keeper, files, clock, keeper.DiaryName);
    }

    // Which part is open

    private enum Part
    {
        Overview,
        Copies,
        LostEntries,
        TextFiles,
        Folders,
        BackupSettings,
    }

    public bool ShowsOverview => _part == Part.Overview;

    public bool ShowsCopies => _part == Part.Copies;

    public bool ShowsLostEntries => _part == Part.LostEntries;

    public bool ShowsTextFiles => _part == Part.TextFiles;

    public bool ShowsFolders => _part == Part.Folders;

    public bool ShowsBackupSettings => _part == Part.BackupSettings;

    /// <summary>The name of the open part, or null on the overview.</summary>
    public string? Heading => _part switch
    {
        Part.Copies => "Go back to an earlier copy",
        Part.LostEntries => "Bring back a deleted entry",
        Part.TextFiles => "Save as text files",
        Part.Folders => "Where it is all kept",
        Part.BackupSettings => "Automatic backups",
        _ => null,
    };

    public void ShowOverview() => Open(Part.Overview);

    // Each looks up on disk what it shows, when it is opened: the overview
    // needs none of it.

    public async void OpenCopies() => await OpenCopiesAsync();

    public async Task OpenCopiesAsync()
    {
        Open(Part.Copies);
        await Copies.LoadAsync();
    }

    public async void OpenLostEntries() => await OpenLostEntriesAsync();

    public async Task OpenLostEntriesAsync()
    {
        Open(Part.LostEntries);
        LostEntries = new LostEntriesViewModel(_keeper, _files, _clock, _broughtBack);
        await LostEntries.LoadAsync();
    }

    public void OpenTextFiles()
    {
        _shown = _findShown();
        OnPropertyChanged(nameof(Filter));
        OnPropertyChanged(nameof(HasLog));
        Open(Part.TextFiles);
    }

    public async void OpenFolders() => await OpenFoldersAsync();

    public async Task OpenFoldersAsync()
    {
        Open(Part.Folders);
        KeptFolders = [.. (await _keeper.MeasureKeptFoldersAsync()).Where(folder => folder.Bytes > 0)];
    }

    public void OpenBackupSettings() => Open(Part.BackupSettings);

    private void Open(Part part)
    {
        // It is about what was done on the part that is left.
        OutMessage = null;
        if (!SetField(ref _part, part, nameof(Heading)))
            return;

        OnPropertyChanged(nameof(ShowsOverview));
        OnPropertyChanged(nameof(ShowsCopies));
        OnPropertyChanged(nameof(ShowsLostEntries));
        OnPropertyChanged(nameof(ShowsTextFiles));
        OnPropertyChanged(nameof(ShowsFolders));
        OnPropertyChanged(nameof(ShowsBackupSettings));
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

    // Backups. The automatic ones join the copies to choose from, so choosing
    // the old folder is all it takes to find them after a lost disk.

    public AutomaticBackupViewModel AutomaticBackup { get; }

    public async void ChooseBackupFolder() => await AutomaticBackup.ChooseFolderAsync();

    public async void TurnOffBackups() => await AutomaticBackup.TurnOffAsync();

    public async void BackUp() => await BackUpAsync();

    public Task BackUpAsync() => WhileBusyAsync(
        async () =>
        {
            var day = _clock.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (await _files.ChooseWhereToSaveBackupAsync($"Inse {day}.zip") is not { } file)
                return;

            await _keeper.BackUpAsync(file);
            OutMessage = $"Your diary is backed up in {file}. Keep it as one file: Inse opens it as it is, without extracting.";
        },
        failure => OutMessage = $"The backup didn't work. {failure}");

    // Getting something back

    public CopiesViewModel Copies { get; }

    /// <summary>What can be chosen for <see cref="OwnCopiesKept"/>.</summary>
    public IReadOnlyList<int> OwnCopiesOffered => RecoveryDepth.Choices;

    /// <summary>
    /// How many of its own copies the app keeps, or null when the settings
    /// can't be read.
    /// </summary>
    public int? OwnCopiesKept
    {
        get => _keeper.OwnCopiesKept;
        // Bound to a list, which picks by setting: like a bound method it only
        // starts the work (ARCHITECTURE).
        set => KeepOwnCopies(value);
    }

    private async void KeepOwnCopies(int? copies) => await KeepOwnCopiesAsync(copies);

    public async Task KeepOwnCopiesAsync(int? copies)
    {
        // A list says null while it is being taken down.
        if (copies is not { } chosen || chosen == _keeper.OwnCopiesKept)
            return;

        OutMessage = null;
        try
        {
            await _keeper.SetOwnCopiesKeptAsync(chosen);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            OutMessage = $"Your choice couldn't be remembered. {e.Message}";
        }

        OnPropertyChanged(nameof(OwnCopiesKept));
    }

    /// <summary>The deleted entries, or null until they are asked for.</summary>
    public LostEntriesViewModel? LostEntries
    {
        get => _lostEntries;
        private set => SetField(ref _lostEntries, value);
    }

    // Text files

    /// <summary>
    /// The diary's filter in words while there is one, or null: the export can
    /// then be of only what it shows (DESIGN §7).
    /// </summary>
    public string? Filter => _shown?.Filter;

    /// <summary>
    /// True when there is a daily log to export. It has a button of its own,
    /// so a folder of entries never holds a journal by mistake (DESIGN §7).
    /// </summary>
    public bool HasLog => _hasLog();

    public async void Export() => await ExportAsync();

    public Task ExportAsync() => ExportAsync(only: null);

    public async void ExportShown() => await ExportShownAsync();

    public Task ExportShownAsync() => ExportAsync(only: _shown?.Ids
        ?? throw new InvalidOperationException("The diary's list is not filtered."));

    private Task ExportAsync(IReadOnlySet<Guid>? only) => SaveTextFilesAsync(
        async folder => $"Your entries are text files in {await _keeper.ExportAsync(folder, only)}.");

    public async void ExportLog() => await ExportLogAsync();

    public Task ExportLogAsync() => SaveTextFilesAsync(
        async folder => $"Your daily log is text files in {await _keeper.ExportLogAsync(folder)}.");

    private Task SaveTextFilesAsync(Func<string, Task<string>> saveIn) => WhileBusyAsync(
        async () =>
        {
            if (await _files.ChooseFolderAsync("Choose where to put the text files") is { } folder)
                OutMessage = await saveIn(folder);
        },
        failure => OutMessage = $"The export didn't work. {failure}");

    // Where it is kept

    public string Folder => _keeper.DiaryFolder;

    /// <summary>Those that hold something.</summary>
    public IReadOnlyList<KeptFolder> KeptFolders
    {
        get => _keptFolders;
        private set => SetField(ref _keptFolders, value);
    }

    public async void RevealFolder() => await RevealAsync(Folder);

    // An object, because Avalonia binds a button to a method with one
    // parameter only when it is that.
    public async void RevealKeptFolder(object kept) => await RevealAsync(((KeptFolder)kept).Folder);

    internal async Task RevealAsync(string folder)
    {
        OutMessage = await _files.OpenFolderAsync(folder)
            ? null
            : $"The folder couldn't be opened from here. It is {folder}.";
    }

    // Busy from before the question where to put a file, so the page stays as
    // it is until the answer has been carried out and said.
    private async Task WhileBusyAsync(Func<Task> action, Action<string> sayWhatFailed)
    {
        SetBusy(true);
        OutMessage = null;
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
    }
}
