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

    /// <summary>What every copy holds and the diary does not.</summary>
    public List<LostEntryOffer> LostEntries { get; } = [];

    /// <summary>The same for one copy, in place of what all of them hold.</summary>
    public Dictionary<DiaryCopy, List<LostEntryOffer>> LostEntriesIn { get; } = [];

    /// <summary>The copies that cannot be read, whatever the check says.</summary>
    public HashSet<DiaryCopy> Unreadable { get; } = [];

    /// <summary>When set, a look into a copy waits for it.</summary>
    public Task? Look { get; set; }

    public Task SetBackupFolderAsync(string? folder)
    {
        Do($"set folder {folder}");
        BackupFolder = folder;
        SettingsAreUnreadable = false;
        return Task.CompletedTask;
    }

    public int? OwnCopiesKept { get; set; } = RecoveryDepth.Fewest;

    public Task SetOwnCopiesKeptAsync(int copies)
    {
        Do($"keep {copies} copies");
        OwnCopiesKept = copies;
        return Task.CompletedTask;
    }

    public Task BackUpAutomaticallyAsync()
    {
        Do("back up automatically");
        return Task.CompletedTask;
    }

    public Task<DateTime?> FindNewestBackupAsync() => Task.FromResult(NewestBackup);

    /// <summary>When set, a backup takes until it is done.</summary>
    public Task? BackingUp { get; set; }

    public async Task BackUpAsync(string file)
    {
        if (BackingUp is { } backingUp)
            await backingUp;
        Do($"back up to {file}");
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

    public async Task<IReadOnlyList<LostEntryOffer>> FindLostEntriesAsync(DiaryCopy copy)
    {
        if (Look is { } look)
            await look;

        return Unreadable.Contains(copy)
            ? throw new IOException("The stick is gone.")
            : [.. LostEntriesIn.GetValueOrDefault(copy, LostEntries)];
    }

    public List<KeptFolder> KeptFolders { get; } = [new("/data/damaged", "Damaged files", 2000)];

    public Task<IReadOnlyList<KeptFolder>> MeasureKeptFoldersAsync() =>
        Task.FromResult<IReadOnlyList<KeptFolder>>([.. KeptFolders]);

    private void Do(string call)
    {
        Calls.Add(call);
        if (Failure is not null)
            throw Failure;
    }
}
