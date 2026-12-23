// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Tests;

/// <summary>
/// A keeper that reaches no disk: it answers with what the test put in it,
/// logs what it was asked to do, and fails when told to.
/// </summary>
internal sealed class FakeDiaryKeeper : IDiaryKeeper
{
    public string DiaryName => "Physics";

    public string DiaryFolder => "/data/profiles/default";

    public string? BackupFolder { get; set; }

    public bool SettingsAreUnreadable { get; set; }

    /// <summary>What was asked for, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Thrown by everything that would write, when set.</summary>
    public Exception? Failure { get; set; }

    public DateTime? NewestBackup { get; set; }

    public List<KeptCopy> Copies { get; } = [];

    public CopyCheck Check { get; set; } = new CopyCheck.Passed();

    public List<LostEntryOffer> LostEntries { get; } = [];

    public Task SetBackupFolderAsync(string? folder)
    {
        Do($"set folder {folder}");
        BackupFolder = folder;
        SettingsAreUnreadable = false;
        return Task.CompletedTask;
    }

    public Task BackUpAutomaticallyAsync()
    {
        Do("back up automatically");
        return Task.CompletedTask;
    }

    public Task<DateTime?> FindNewestBackupAsync() => Task.FromResult(NewestBackup);

    public Task BackUpAsync(string file)
    {
        Do($"back up to {file}");
        return Task.CompletedTask;
    }

    /// <summary>The ids the last export was narrowed to, or null.</summary>
    public IReadOnlySet<Guid>? Exported { get; private set; }

    public Task<string> ExportAsync(string folder, IReadOnlySet<Guid>? only = null)
    {
        Exported = only;
        Do($"export to {folder}");
        return Task.FromResult(folder + "/export");
    }

    public Task<string> ExportLogAsync(string folder)
    {
        Do($"export log to {folder}");
        return Task.FromResult(folder + "/log");
    }

    public Task<IReadOnlyList<KeptCopy>> FindCopiesAsync() =>
        Task.FromResult<IReadOnlyList<KeptCopy>>([.. Copies]);

    public Task<CopyCheck> CheckAsync(DiaryCopy copy) => Task.FromResult(Check);

    public Task RestoreAsync(DiaryCopy copy)
    {
        Do($"restore {copy.TakenAt:yyyy-MM-dd}");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LostEntryOffer>> FindLostEntriesAsync(DiaryCopy copy) =>
        Task.FromResult<IReadOnlyList<LostEntryOffer>>([.. LostEntries]);

    public Task<IReadOnlyList<KeptFolder>> MeasureKeptFoldersAsync() =>
        Task.FromResult<IReadOnlyList<KeptFolder>>(
            [new KeptFolder("/data/damaged", "Damaged files", 2000)]);

    private void Do(string call)
    {
        Calls.Add(call);
        if (Failure is not null)
            throw Failure;
    }
}
