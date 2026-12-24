// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Papers;

namespace StudyDiary.Data.Tests;

public class AutomaticBackupsShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private string OurFolder => Path.Combine(_profile.Chosen, "Fledge backups");

    private string[] BackupNames() =>
        [.. AutomaticBackups.AllIn(_profile.Chosen).Select(backup => Path.GetFileName(backup.FilePath))];

    // One more change and a backup of it, the given time after the last.
    private async Task ChangeAndBackUpAfterAsync(IProfileStore store, TimeSpan wait)
    {
        _profile.Clock.Advance(wait);
        await store.AddAsync(TestProfile.AnEntry());
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
    }

    [Fact]
    public async Task WriteOnlyInsideAFolderOfTheirOwn()
    {
        var store = await _profile.CreateWithAsync("Phonons");

        await store.BackUpAutomaticallyAsync(_profile.Chosen);

        Assert.Equal([OurFolder], Directory.GetFileSystemEntries(_profile.Chosen));
        Assert.Equal(["2026-12-22_14-30-00+0100.zip"], BackupNames());
    }

    // The app was called StudyDiary until 0.21.0.
    [Fact]
    public async Task GoOnInTheFolderThatHasTheEarlierOnes()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        var former = Path.Combine(_profile.Chosen, "StudyDiary backups");
        Directory.Move(OurFolder, former);

        await ChangeAndBackUpAfterAsync(store, TimeSpan.FromDays(1));

        Assert.Equal([former], Directory.GetFileSystemEntries(_profile.Chosen));
        Assert.Equal(2, BackupNames().Length);
    }

    [Fact]
    public async Task BringEverythingBack()
    {
        var store = await _profile.CreateWithAsync("Phonons", "Magnons");
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        Directory.Delete(_profile.Folder, recursive: true);

        await JsonEntryStore.RestoreAsync(
            _profile.Folder, AutomaticBackups.AllIn(_profile.Chosen)[^1], _profile.Clock);

        Assert.Equal(["Phonons", "Magnons"], await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task SkipADiaryThatHasNotChanged()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        _profile.Clock.Advance(TimeSpan.FromDays(3));

        await store.BackUpAutomaticallyAsync(_profile.Chosen);

        Assert.Single(BackupNames());
    }

    // Such as an image the user found and put back: no entry has changed.
    [Fact]
    public async Task NoticeAnImageTheNewestLacks()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var gone = await _profile.AddImageAsync();
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        _profile.Clock.Advance(TimeSpan.FromDays(1));
        await _profile.AddImageAsync();

        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        Assert.Equal(2, BackupNames().Length);

        // One that went missing is no reason: the newest backup still has it.
        File.Delete(_profile.AttachmentPath(gone));
        _profile.Clock.Advance(TimeSpan.FromDays(1));
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        Assert.Equal(2, BackupNames().Length);
    }

    [Fact]
    public async Task SkipADiaryWithNoEntries()
    {
        var store = await _profile.CreateAsync();

        await store.BackUpAutomaticallyAsync(_profile.Chosen);

        Assert.Empty(Directory.GetFileSystemEntries(_profile.Chosen));
    }

    [Fact]
    public async Task ReplaceADamagedNewestBackupWithAnother()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        File.WriteAllText(AutomaticBackups.AllIn(_profile.Chosen)[0].FilePath, "half a file");

        await store.BackUpAutomaticallyAsync(_profile.Chosen);

        Assert.Equal(2, BackupNames().Length);
        Assert.IsType<CopyCheck.Passed>(
            await JsonEntryStore.CheckCopyAsync(store.NewestAutomaticBackup(_profile.Chosen)!));
    }

    [Fact]
    public async Task ReportAMissingFolderAndNotCreateIt()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var stick = Path.Combine(_profile.Chosen, "stick");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => store.BackUpAutomaticallyAsync(stick));

        Assert.False(Directory.Exists(stick));
    }

    [Fact]
    public async Task KeepTheNewestTenAndTheFirstOfTheMonth()
    {
        var store = await _profile.CreateAsync();
        for (var i = 0; i < 13; i++)
            await ChangeAndBackUpAfterAsync(store, TimeSpan.FromHours(1));

        var names = BackupNames();

        Assert.Equal(11, names.Length);
        Assert.Equal("2026-12-22_15-30-00+0100.zip", names[0]);
        Assert.Equal("2026-12-22_18-30-00+0100.zip", names[1]);
    }

    [Fact]
    public async Task ReachBackTwelveMonths()
    {
        var store = await _profile.CreateAsync();
        for (var i = 0; i < 40; i++)
            await ChangeAndBackUpAfterAsync(store, TimeSpan.FromDays(15));

        var oldest = AutomaticBackups.AllIn(_profile.Chosen)[0].TakenAt;
        var newest = AutomaticBackups.AllIn(_profile.Chosen)[^1].TakenAt;

        Assert.Equal(11, (newest.Year - oldest.Year) * 12 + newest.Month - oldest.Month);
    }

    [Fact]
    public async Task NeverDeleteAFileTheyDidNotName()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        var mine = Path.Combine(Directory.GetDirectories(OurFolder)[0], "before the exam.zip");
        File.WriteAllText(mine, "mine");

        for (var i = 0; i < 13; i++)
            await ChangeAndBackUpAfterAsync(store, TimeSpan.FromHours(1));

        Assert.True(File.Exists(mine));
    }

    // After a lost disk the app starts a new diary. If its backups pushed
    // out the old diary's, there would soon be nothing left to restore.
    [Fact]
    public async Task KeepTheBackupsOfAnotherDiaryApart()
    {
        await (await _profile.CreateWithAsync("Phonons")).BackUpAutomaticallyAsync(_profile.Chosen);
        var old = AutomaticBackups.AllIn(_profile.Chosen)[0];
        Directory.Delete(_profile.Folder, recursive: true);

        var store = await _profile.CreateAsync();
        Assert.Null(store.NewestAutomaticBackup(_profile.Chosen));
        for (var i = 0; i < 13; i++)
            await ChangeAndBackUpAfterAsync(store, TimeSpan.FromHours(1));

        Assert.Equal(old, AutomaticBackups.AllIn(_profile.Chosen)[0]);
        Assert.Equal(2, Directory.GetDirectories(OurFolder).Length);
    }

    // Papers, each kept once beside the zips (DESIGN §7)

    private string[] PaperCopyNames() =>
        [.. Directory.GetFiles(Path.Combine(Directory.GetDirectories(OurFolder)[0], "papers"))
            .Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

    private async Task<(IProfileStore Store, PdfFile Pdf)> CreateWithAPaperAsync()
    {
        var store = await _profile.CreateAsync();
        var pdf = await _profile.AddPdfAsync();
        await store.AddPaperAsync(TestProfile.APaper(pdf));
        return (store, pdf);
    }

    [Fact]
    public async Task KeepAPaperOnceAndOutOfEveryZip()
    {
        var (store, pdf) = await CreateWithAPaperAsync();

        for (var i = 0; i < 3; i++)
            await ChangeAndBackUpAfterAsync(store, TimeSpan.FromHours(1));

        Assert.Equal([pdf.Name], PaperCopyNames());
        foreach (var backup in AutomaticBackups.AllIn(_profile.Chosen))
        {
            using var zip = System.IO.Compression.ZipFile.OpenRead(backup.FilePath);
            Assert.DoesNotContain(zip.Entries, item => item.FullName.EndsWith(".pdf"));
        }
    }

    // A computer that has never had the paper: nothing is left but the folder
    // the user chose.
    [Fact]
    public async Task BringPapersBackFromBesideTheZips()
    {
        var (store, pdf) = await CreateWithAPaperAsync();
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        Directory.Delete(Path.Combine(_profile.Root, "profiles"), recursive: true);

        var restored = await JsonEntryStore.RestoreAsync(
            _profile.Folder, AutomaticBackups.AllIn(_profile.Chosen)[^1], _profile.Clock);

        Assert.Equal(TestProfile.APdf(), File.ReadAllBytes(restored.PaperFiles.Find(pdf.Name)!));
    }

    [Fact]
    public async Task RestoreWithoutAPaperThatIsNotThere()
    {
        var (store, pdf) = await CreateWithAPaperAsync();
        await store.AddAsync(TestProfile.AnEntry("Phonons"));
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        Directory.Delete(_profile.Folder, recursive: true);
        Directory.Delete(Path.Combine(Directory.GetDirectories(OurFolder)[0], "papers"), recursive: true);

        var restored = await JsonEntryStore.RestoreAsync(
            _profile.Folder, AutomaticBackups.AllIn(_profile.Chosen)[^1], _profile.Clock);

        Assert.Null(restored.PaperFiles.Find(pdf.Name));
        Assert.Single(await restored.GetPapersAsync());
        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
    }

    // The program a paper is read in may save marks into it.
    [Fact]
    public async Task KeepAPaperAgainOnceItWasMarkedElsewhere()
    {
        var (store, pdf) = await CreateWithAPaperAsync();
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        var marked = TestProfile.APdf("pages and marks");
        File.WriteAllBytes(_profile.PaperPath(pdf), marked);

        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        await store.BackUpAutomaticallyAsync(_profile.Chosen);

        var second = pdf.Name.Replace(".pdf", "_2.pdf");
        Assert.Equal([pdf.Name, second], PaperCopyNames());
        Assert.Single(BackupNames());

        Directory.Delete(_profile.Folder, recursive: true);
        await JsonEntryStore.RestoreAsync(
            _profile.Folder, AutomaticBackups.AllIn(_profile.Chosen)[^1], _profile.Clock);
        Assert.Equal(marked, File.ReadAllBytes(_profile.PaperPath(pdf)));
    }

    [Fact]
    public async Task KeepACopyOfAPaperThatIsGone()
    {
        var (store, pdf) = await CreateWithAPaperAsync();
        await store.BackUpAutomaticallyAsync(_profile.Chosen);
        File.Delete(_profile.PaperPath(pdf));

        await ChangeAndBackUpAfterAsync(store, TimeSpan.FromHours(1));

        Assert.Equal([pdf.Name], PaperCopyNames());
    }
}
