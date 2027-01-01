// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;
using StudyDiary.Domain.Scheduling;
using System.Diagnostics;

namespace StudyDiary.App;

/// <summary>
/// Opens the diary, shows it, and does for the screens what reaches the disk:
/// the one place that names the JSON store (ARCHITECTURE).
/// </summary>
internal sealed class DiaryKeeper : IDiaryKeeper
{
    // Written into profile.json on the first run, and shown only once
    // there is a picker (DESIGN §6), or when a restore asks.
    private const string DefaultProfileName = "Default";

    private readonly MainWindowViewModel _window;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly AppSettings _settings;
    private readonly IThemeKeeper _themes;
    private readonly IPaperOpener _opener;
    private readonly IShownDays _shownDays;
    private readonly IQuickCapture _quickCapture;
    private readonly IGuideKeeper _guides;
    private readonly IAppMenu? _appMenu;
    private readonly IProgramPlace? _programPlace;
    private readonly IScreenshots _screenshots;
    private readonly IZoomKeeper _zooms;

    private IProfileStore? _store;
    private DiaryViewModel? _diary;

    // False while a store is being closed or exchanged: it takes nothing more.
    private bool _isInUse;

    public DiaryKeeper(
        MainWindowViewModel window, IFilePicker files, TimeProvider clock,
        AppSettings settings, IThemeKeeper themes, IQuickCapture quickCapture,
        IAppMenu? appMenu, IProgramPlace? programPlace, IScreenshots screenshots, string diaryFolder)
    {
        _window = window;
        _files = files;
        _clock = clock;
        _settings = settings;
        _themes = themes;
        _opener = new PaperOpener(settings);
        _shownDays = new ShownDays(settings);
        _quickCapture = quickCapture;
        _guides = new GuideKeeper(settings);
        _appMenu = appMenu;
        _programPlace = programPlace;
        _screenshots = screenshots;
        _zooms = new ZoomKeeper(settings);
        DiaryFolder = diaryFolder;
    }

    public string DiaryFolder { get; }

    public string DiaryName => Store.ProfileName;

    public string? BackupFolder => _settings.AutomaticBackupFolder;

    public bool SettingsAreUnreadable => _settings.CouldNotBeRead;

    private IProfileStore Store =>
        _store ?? throw new InvalidOperationException("No diary is open.");

    /// <summary>
    /// Opens the diary and shows whatever screen the outcome asks for.
    /// </summary>
    /// <param name="notice">Something to say above the diary, or null.</param>
    public async Task OpenAsync(string? notice = null)
    {
        var outcome = await JsonEntryStore.OpenAsync(DiaryFolder, _clock, () => OwnCopiesKept);

        switch (outcome)
        {
            case OpenOutcome.Opened opened:
                await ShowDiaryAsync(opened.Store, Joined(notice, NoticeOf(opened.Change)));
                break;

            case OpenOutcome.NoProfile:
                await ShowDiaryAsync(
                    await JsonEntryStore.CreateAsync(DiaryFolder, DefaultProfileName, _clock, () => OwnCopiesKept),
                    notice);
                break;

            case OpenOutcome.Newer newer:
                _window.ShowNewer(new NewerViewModel(
                    newer.FileSchemaVersion, newer.SupportedSchemaVersion));
                break;

            case OpenOutcome.Damaged damaged:
                await ShowDamagedAsync(damaged);
                break;

            default:
                throw new UnreachableException($"Open returned an unknown outcome: {outcome}");
        }
    }

    /// <summary>
    /// Shows what quick capture has left since the last look. Nothing when no
    /// diary is open: it stays where it is until one is.
    /// </summary>
    public async Task TakeInCapturedAsync()
    {
        if (!_isInUse || _diary is not { } diary)
            return;

        var taken = await Store.TakeInCapturedAsync();
        diary.Show(taken.Entries);
        diary.DailyLog.Show(taken.Posts);
    }

    /// <summary>
    /// Has the menu show the keys of quick capture as they are now. Nothing
    /// when no diary is open.
    /// </summary>
    public Task LoadCaptureKeysAsync() => _diary?.LoadCaptureKeysAsync() ?? Task.CompletedTask;

    /// <summary>
    /// Makes today's automatic backup if the diary has been left open and has
    /// none yet. Nothing when no diary is open.
    /// </summary>
    public Task BackUpOnceADayAsync() =>
        _diary?.AutomaticBackup.RunOnceADayAsync() ?? Task.CompletedTask;

    /// <summary>
    /// Finishes whatever is being saved, after a last automatic backup. A
    /// backup that fails is tried again, and spoken of, at the next start.
    /// </summary>
    public async Task CloseAsync()
    {
        if (_diary is null)
            return;

        if (_diary.Reader is { } reader)
            await reader.RememberPlaceAsync();

        // Into the last backup too.
        await TakeInCapturedAsync();
        _isInUse = false;
        await _diary.AutomaticBackup.RunAsync();
        await Store.CloseAsync();
    }

    public async Task<IReadOnlyList<KeptCopy>> FindCopiesAsync() => await Task.Run(() =>
    {
        IEnumerable<KeptCopy> copies =
        [
            .. DiaryCopies.Recovery(DiaryFolder)
                .Select(copy => new KeptCopy(copy, "Inse's own copy")),
            .. DiaryCopies.BeforeRestores(DiaryFolder)
                .Select(copy => new KeptCopy(copy, "What a restore replaced")),
            .. FindAutomaticBackups(),
        ];

        return copies.OrderByDescending(copy => copy.Copy.TakenAt).ToList();
    });

    public async Task<CopyCheck> CheckAsync(DiaryCopy copy) =>
        await Task.Run(() => JsonEntryStore.CheckCopyAsync(copy));

    public async Task RestoreAsync(DiaryCopy copy)
    {
        _isInUse = false;
        _diary?.PutOutOfUse();

        // The open store would write its own entries over the restored ones.
        if (_store is not null)
            await _store.CloseAsync();

        try
        {
            var store = await JsonEntryStore.RestoreAsync(DiaryFolder, copy, _clock, () => OwnCopiesKept);
            await ShowDiaryAsync(
                store, MissingPdfs.Notice(await store.GetPapersAsync(), store.PaperFiles));
        }
        catch (Exception e) when (OutsideFailure.Is(e) && _store is not null)
        {
            // The closed store cannot go on, so the diary is opened afresh,
            // as whatever is on disk. With no diary open, the damaged screen
            // is still there to say it.
            await OpenAsync($"The restore didn't work. {e.Message}");
        }
    }

    public Task SetBackupFolderAsync(string? folder) =>
        _settings.SetAutomaticBackupFolderAsync(folder);

    public int? OwnCopiesKept => _settings.RecoveryCopiesKept;

    public Task SetOwnCopiesKeptAsync(int copies) => _settings.SetRecoveryCopiesKeptAsync(copies);

    // Off the UI thread, like everything that writes outside the data
    // folder: a slow stick must not freeze the window.
    public async Task BackUpAutomaticallyAsync()
    {
        if (BackupFolder is { } folder)
            await Task.Run(() => Store.BackUpAutomaticallyAsync(folder));
    }

    public async Task<DateTime?> FindNewestBackupAsync() =>
        BackupFolder is { } folder
            ? await Task.Run(() => Store.NewestAutomaticBackup(folder)?.TakenAt)
            : null;

    public Task BackUpAsync(string file) => Task.Run(() => Store.BackUpAsync(file));

    public Task<string> ExportAsync(string folder, IReadOnlySet<Guid>? only = null) =>
        Task.Run(() => Store.ExportAsync(folder, only));

    public Task<string> ExportLogAsync(string folder) =>
        Task.Run(() => Store.ExportLogAsync(folder));

    public async Task<IReadOnlyList<LostEntryOffer>> FindLostEntriesAsync(DiaryCopy copy) =>
        [.. (await Store.FindLostEntriesAsync(copy))
            .Select(lost => new LostEntryOffer(lost.Entry, lost.Paper, () => Store.BringBackAsync(lost)))];

    public async Task<IReadOnlyList<KeptFolder>> MeasureKeptFoldersAsync() =>
        await Task.Run(() => DiaryCopies.KeptForever(DiaryFolder)
            .Select(kept => new KeptFolder(kept.Folder, Holds(kept.Archive), kept.Bytes))
            .ToList());

    private static string Holds(Archive archive) => archive switch
    {
        Archive.Attachments => "Images, also those of deleted entries",
        Archive.Papers => "PDFs, also those of deleted papers",
        Archive.Damaged => "Damaged files, as they were found",
        Archive.PreRestore => "Diaries that a restore replaced",
        Archive.PreUpgrade => "The diary as older versions left it",
        _ => throw new UnreachableException($"Unknown archive: {archive}"),
    };

    // A stick that is not plugged in, or a folder that will not open, leaves
    // the other copies to choose from.
    private IEnumerable<KeptCopy> FindAutomaticBackups()
    {
        if (BackupFolder is not { } folder)
            return [];

        try
        {
            return DiaryCopies.AutomaticBackups(folder)
                .Select(copy => _store is null || _store.IsOwnAutomaticBackup(copy, folder)
                    ? new KeptCopy(copy, "Automatic backup")
                    : new KeptCopy(
                        copy, "Automatic backup of an earlier or other diary", IsOfThisDiary: false))
                .ToList();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return [];
        }
    }

    // The rest of the diary's world: the real scheduler, the shipped
    // ladder, and the shared random source for serving.
    private async Task ShowDiaryAsync(IProfileStore store, string? notice)
    {
        _store = store;
        var taken = await store.TakeInCapturedAsync();
        _diary = await DiaryViewModel.LoadAsync(
            store, _clock, new LeitnerScheduler(), LeitnerLadder.Default, Random.Shared,
            keeper: this, _files, _themes, _opener, _shownDays, _quickCapture, new SessionSize(_settings), _guides,
            notice: Joined(notice, NoticeOf(taken.Unreadable)), appMenu: _appMenu, programPlace: _programPlace,
            screenshots: _screenshots, zooms: _zooms);
        _window.ShowDiary(_diary);
        _isInUse = true;

        // After the diary shows: what closing did not manage is made good
        // now, and nobody waits for it.
        await _diary.AutomaticBackup.RunAsync();
    }

    private async Task ShowDamagedAsync(OpenOutcome.Damaged damaged)
    {
        var offer = damaged.NewestPassingCopy is { } copy
            ? new CopyOffer(copy.TakenAt, () => RestoreAsync(copy))
            : null;
        var copies = new CopiesViewModel(this, _files, _clock, DefaultProfileName);
        _window.ShowDamaged(new DamagedViewModel(
            damaged.Detail, damaged.KeptAt, offer, copies, _clock));

        await copies.LoadAsync();
    }

    private static string? Joined(params string?[] notices) =>
        string.Join('\n', notices.OfType<string>()) is { Length: > 0 } joined ? joined : null;

    // Said once per start. The files are left for the user to look into.
    private static string? NoticeOf(IReadOnlyList<string> unreadable) => unreadable.Count == 0
        ? null
        : "What quick capture saved here can't be read, and is not in your diary: "
            + string.Join(", ", unreadable) + ".";

    private static string? NoticeOf(OutsideChange? change)
    {
        if (change is null)
            return null;

        string[] parts =
        [
            .. Differences(change.Entries, "entry", "entries"),
            .. Differences(change.DayLogs, "log post", "log posts"),
            .. Differences(change.Papers, "paper", "papers"),
        ];

        return "Your diary file is not as Inse last saved it: "
            + string.Join(", ", parts)
            + ". If you changed it yourself, all is well. If not, \"Your data\" can bring back "
            + "an entry or a whole copy.";
    }

    private static IEnumerable<string> Differences(
        OutsideChange.Counts counts, string one, string several)
    {
        if (counts.Gone > 0)
            yield return $"{HowMany(counts.Gone)} gone";
        if (counts.Added > 0)
            yield return $"{HowMany(counts.Added)} new";
        if (counts.Changed > 0)
            yield return $"{HowMany(counts.Changed)} different";

        string HowMany(int count) => count == 1 ? $"1 {one} is" : $"{count} {several} are";
    }
}
