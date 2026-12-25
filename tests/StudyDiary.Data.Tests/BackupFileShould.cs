// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;

namespace StudyDiary.Data.Tests;

public class BackupFileShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private string BackupPath => Path.Combine(_profile.Chosen, "my backup.zip");

    private async Task<BackupFile> BackUpAsync(IProfileStore store)
    {
        await store.BackUpAsync(BackupPath);
        return BackupFile.At(BackupPath);
    }

    private Task<IProfileStore> RestoreAsync(DiaryCopy copy) =>
        JsonEntryStore.RestoreAsync(_profile.Folder, copy, _profile.Clock);

    private string[] NamesInTheBackup()
    {
        using var zip = ZipFile.OpenRead(BackupPath);
        return [.. zip.Entries.Select(entry => entry.FullName)];
    }

    private void WriteZip(params (string Name, string Content)[] entries)
    {
        using var zip = ZipFile.Open(BackupPath, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.NoCompression).Open());
            writer.Write(content);
        }
    }

    [Fact]
    public async Task BringEverythingBackAfterTheDataFolderIsGone()
    {
        var store = await _profile.CreateWithAsync("Phonons", "Magnons");
        var payload = File.ReadAllText(_profile.PayloadPath);
        var header = File.ReadAllText(_profile.HeaderPath);
        var backup = await BackUpAsync(store);
        Directory.Delete(Path.Combine(_profile.Root, "profiles"), recursive: true);

        await RestoreAsync(backup);

        Assert.Equal(payload, File.ReadAllText(_profile.PayloadPath));
        Assert.Equal(header, File.ReadAllText(_profile.HeaderPath));
    }

    // The names a backup made on any system must have, so that every other
    // one can read it.
    [Fact]
    public async Task HoldTheWholeFolderExceptWhatDesignLeavesOut()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        using var held = ProfileLock.TryTake(_profile.Folder);
        Directory.CreateDirectory(Path.Combine(_profile.Folder, "attachments"));
        File.WriteAllText(Path.Combine(_profile.Folder, "attachments", "a3f2.png"), "image");
        Directory.CreateDirectory(Path.Combine(_profile.Folder, "damaged", "x"));
        File.WriteAllText(Path.Combine(_profile.Folder, "damaged", "x", "payload.json"), "{");
        File.WriteAllText(_profile.PayloadPath + ".tmp", "half");

        await BackUpAsync(store);

        Assert.Equal(
            [
                "profiles/default/attachments/a3f2.png",
                "profiles/default/damaged/x/payload.json",
                "profiles/default/payload.json",
                "profiles/default/profile.json",
            ],
            NamesInTheBackup().Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task BringTheArchivesBackWithoutReplacingAny()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var archive = Path.Combine(_profile.Folder, "damaged", "x");
        Directory.CreateDirectory(archive);
        File.WriteAllText(Path.Combine(archive, "one"), "as backed up");
        File.WriteAllText(Path.Combine(archive, "two"), "as backed up");
        var backup = await BackUpAsync(store);
        File.WriteAllText(Path.Combine(archive, "one"), "newer");
        File.Delete(Path.Combine(archive, "two"));

        await RestoreAsync(backup);

        Assert.Equal("newer", File.ReadAllText(Path.Combine(archive, "one")));
        Assert.Equal("as backed up", File.ReadAllText(Path.Combine(archive, "two")));
    }

    // One letter changed on a failing disk or stick. The text still reads as
    // a diary, so only the zip's own checksum can tell.
    [Fact]
    public async Task RefuseABackupWhoseTextHasChangedSinceItWasWritten()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        WriteZip(
            ("profiles/default/profile.json", File.ReadAllText(_profile.HeaderPath)),
            ("profiles/default/payload.json", File.ReadAllText(_profile.PayloadPath)));
        ChangeInTheZip("Phonons", "Phonens");
        var before = File.ReadAllText(_profile.PayloadPath);

        var refused = Assert.IsType<CopyCheck.Refused>(await JsonEntryStore.CheckCopyAsync(BackupFile.At(BackupPath)));

        Assert.Equal("payload.json in this backup is damaged.", refused.Detail.Message);
        await Assert.ThrowsAsync<InvalidOperationException>(() => RestoreAsync(BackupFile.At(BackupPath)));
        Assert.Equal(before, File.ReadAllText(_profile.PayloadPath));
    }

    // The zip keeps text as it is only when told not to compress it.
    private void ChangeInTheZip(string from, string to)
    {
        var bytes = File.ReadAllBytes(BackupPath);
        var at = bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(from));
        Assert.NotEqual(-1, at);
        Encoding.UTF8.GetBytes(to).CopyTo(bytes, at);
        File.WriteAllBytes(BackupPath, bytes);
    }

    [Fact]
    public async Task BringTheImagesBackAfterTheDataFolderIsGone()
    {
        var store = await _profile.CreateAsync();
        var image = await _profile.AddImageAsync(new string('x', 200_000));
        await store.AddAsync(TestProfile.AnEntry("Phonons", $"![dispersion.png]({image})"));
        var backup = await BackUpAsync(store);
        Directory.Delete(Path.Combine(_profile.Root, "profiles"), recursive: true);

        var restored = await RestoreAsync(backup);

        Assert.Contains(image, Assert.Single(await restored.GetAllAsync()).Body);
        Assert.Equal(
            TestProfile.AnImage(new string('x', 200_000)), File.ReadAllBytes(_profile.AttachmentPath(image)));
    }

    [Fact]
    public async Task KeepTheImagesOfTheDiaryARestoreReplaces()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var backup = await BackUpAsync(store);
        var image = await _profile.AddImageAsync();

        await RestoreAsync(backup);

        Assert.True(File.Exists(_profile.AttachmentPath(image)));
    }

    // After a lost disk the new diary has none of the old one's images.
    [Fact]
    public async Task GiveADeletedEntryItsImagesToo()
    {
        var store = await _profile.CreateAsync();
        var (mine, other) = (await _profile.AddImageAsync(), await _profile.AddImageAsync());
        await store.AddAsync(TestProfile.AnEntry("Phonons", $"![plot]({mine})"));
        await store.AddAsync(TestProfile.AnEntry("Magnons", $"![plot]({other})"));
        var backup = await BackUpAsync(store);
        Directory.Delete(_profile.Folder, recursive: true);
        store = await _profile.CreateAsync();

        var lost = (await store.FindLostEntriesAsync(backup)).Single(lost => lost.Entry.Title == "Phonons");
        await store.BringBackAsync(lost);

        Assert.True(File.Exists(_profile.AttachmentPath(mine)));
        Assert.False(File.Exists(_profile.AttachmentPath(other)));
    }

    [Fact]
    public async Task GiveADeletedEntryItsWordsWhenTheBackupIsOutOfReach()
    {
        var store = await _profile.CreateAsync();
        await store.AddAsync(TestProfile.AnEntry("Phonons", $"![plot]({await _profile.AddImageAsync()})"));
        var backup = await BackUpAsync(store);
        await store.DeleteAsync((await store.GetAllAsync())[0].Id);
        var lost = Assert.Single(await store.FindLostEntriesAsync(backup));
        File.Delete(BackupPath);

        await store.BringBackAsync(lost);

        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task BeLeftAsItWasByARestore()
    {
        var backup = await BackUpAsync(await _profile.CreateWithAsync("Phonons"));
        var before = File.ReadAllBytes(BackupPath);

        await RestoreAsync(backup);

        Assert.Equal(before, File.ReadAllBytes(BackupPath));
    }

    [Fact]
    public async Task ReplaceTheDiaryRatherThanMergeWithIt()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var backup = await BackUpAsync(store);
        await store.AddAsync(TestProfile.AnEntry("Written since"));

        await RestoreAsync(backup);

        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task UndoARestoreFromTheCopyKeptBeforeIt()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var backup = await BackUpAsync(store);
        await store.AddAsync(TestProfile.AnEntry("Written since"));
        await RestoreAsync(backup);

        var kept = Assert.Single(DiaryCopies.BeforeRestores(_profile.Folder));
        Assert.StartsWith(_profile.PreRestoreFolder, Assert.IsType<BackupFile>(kept).FilePath);
        await RestoreAsync(kept);

        Assert.Equal(["Phonons", "Written since"], await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task KeepADamagedDiaryBeforeReplacingIt()
    {
        var backup = await BackUpAsync(await _profile.CreateWithAsync("Phonons"));
        File.WriteAllText(_profile.PayloadPath, "broken by hand");

        await RestoreAsync(backup);

        var kept = Assert.Single(DiaryCopies.BeforeRestores(_profile.Folder));
        using var zip = ZipFile.OpenRead(Assert.IsType<BackupFile>(kept).FilePath);
        using var reader = new StreamReader(zip.GetEntry("profiles/default/payload.json")!.Open());
        Assert.Equal("broken by hand", reader.ReadToEnd());
        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task KeepNothingBeforeARestoreIntoAnEmptyFolder()
    {
        var backup = await BackUpAsync(await _profile.CreateWithAsync("Phonons"));
        Directory.Delete(_profile.Folder, recursive: true);

        await RestoreAsync(backup);

        Assert.Empty(DiaryCopies.BeforeRestores(_profile.Folder));
    }

    [Fact]
    public async Task ReplaceAnEarlierBackupOfTheSameName()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await BackUpAsync(store);
        await store.AddAsync(TestProfile.AnEntry("Magnons"));

        await RestoreAsync(await BackUpAsync(store));

        Assert.Equal(["Phonons", "Magnons"], await _profile.TitlesOnDiskAsync());
        Assert.Equal([BackupPath], Directory.GetFiles(_profile.Chosen));
    }

    // The diary was broken by something else while it was open. An earlier
    // backup under the same name must survive that.
    [Fact]
    public async Task KeepAnEarlierBackupWhenTheDiaryCannotBeRead()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await BackUpAsync(store);
        var before = File.ReadAllBytes(BackupPath);
        File.WriteAllText(_profile.PayloadPath, "broken by hand");

        await Assert.ThrowsAsync<IOException>(() => store.BackUpAsync(BackupPath));

        Assert.Equal(before, File.ReadAllBytes(BackupPath));
    }

    [Fact]
    public async Task RefuseAPlaceInsideTheDiaryItself()
    {
        var store = await _profile.CreateWithAsync("Phonons");

        await Assert.ThrowsAsync<IOException>(
            () => store.BackUpAsync(Path.Combine(_profile.Folder, "backup.zip")));
        await Assert.ThrowsAsync<IOException>(
            () => store.BackUpAutomaticallyAsync(_profile.Folder));

        Assert.Empty(Directory.GetFiles(_profile.Folder, "*.zip", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task PassTheCheckWhenItIsWhole()
    {
        var backup = await BackUpAsync(await _profile.CreateWithAsync("Phonons"));

        Assert.IsType<CopyCheck.Passed>(await JsonEntryStore.CheckCopyAsync(backup));
    }

    [Fact]
    public async Task BeRefusedWhenItIsNotAZipFile()
    {
        File.WriteAllText(BackupPath, "a letter to my grandmother");

        var refused = Assert.IsType<CopyCheck.Refused>(
            await JsonEntryStore.CheckCopyAsync(BackupFile.At(BackupPath)));

        Assert.Equal("my backup.zip", refused.Detail.FileName);
    }

    [Fact]
    public async Task BeRefusedWhenItIsAZipFileOfSomethingElse()
    {
        WriteZip(("holiday/beach.jpg", "image"));

        Assert.IsType<CopyCheck.Refused>(
            await JsonEntryStore.CheckCopyAsync(BackupFile.At(BackupPath)));
    }

    [Fact]
    public async Task BeRefusedWhenAFileIsMissingFromIt()
    {
        WriteZip(("profiles/default/profile.json", """{ "schemaVersion": 1 }"""));

        var refused = Assert.IsType<CopyCheck.Refused>(
            await JsonEntryStore.CheckCopyAsync(BackupFile.At(BackupPath)));

        Assert.Equal("payload.json", refused.Detail.FileName);
    }

    // As a download that broke off, or a stick going bad, leaves one.
    [Theory]
    [InlineData(0.3)]
    [InlineData(0.9)]
    public async Task BeRefusedWhenPartOfItIsMissing(double part)
    {
        await BackUpAsync(await _profile.CreateWithAsync("Phonons", "Magnons"));
        var whole = File.ReadAllBytes(BackupPath);
        File.WriteAllBytes(BackupPath, whole[..(int)(whole.Length * part)]);

        Assert.IsType<CopyCheck.Refused>(
            await JsonEntryStore.CheckCopyAsync(BackupFile.At(BackupPath)));
    }

    [Fact]
    public async Task BeCalledNewerWhenALaterVersionMadeIt()
    {
        await _profile.CreateWithAsync("Phonons");
        var header = JsonNode.Parse(File.ReadAllText(_profile.HeaderPath))!;
        header["schemaVersion"] = JsonEntryStore.CurrentSchemaVersion + 1;
        header["colour"] = "blue";
        WriteZip(
            ("profiles/default/profile.json", header.ToJsonString()),
            ("profiles/default/payload.json", "{}"));

        Assert.Equal(
            new CopyCheck.Newer(
                JsonEntryStore.CurrentSchemaVersion + 1, JsonEntryStore.CurrentSchemaVersion),
            await JsonEntryStore.CheckCopyAsync(BackupFile.At(BackupPath)));
    }

    [Fact]
    public async Task LeaveTheDiaryAloneWhenItNoLongerPassesTheCheck()
    {
        await _profile.CreateWithAsync("Phonons");
        File.WriteAllText(BackupPath, "not a zip");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => RestoreAsync(BackupFile.At(BackupPath)));

        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
        Assert.Empty(DiaryCopies.BeforeRestores(_profile.Folder));
    }

    [Fact]
    public async Task NeverWriteOutsideTheProfile()
    {
        await _profile.CreateWithAsync("Phonons");
        WriteZip(
            ("profiles/default/profile.json", File.ReadAllText(_profile.HeaderPath)),
            ("profiles/default/payload.json", File.ReadAllText(_profile.PayloadPath)),
            ("profiles/default/../../escaped.txt", "gotcha"));

        await RestoreAsync(BackupFile.At(BackupPath));

        Assert.Empty(Directory.GetFiles(_profile.Root, "escaped.txt", SearchOption.AllDirectories));
    }

    // Made by this app on Linux and kept in the repository. The tests also
    // run on Windows, which is what this one is for.
    [Fact]
    public async Task RestoreABackupMadeOnLinux()
    {
        var backup = BackupFile.At(
            Path.Combine(AppContext.BaseDirectory, "GoldenBackups", "made-on-linux.zip"));

        await RestoreAsync(backup);

        Assert.Equal(["Värmeledning: ∇·q", "Magnons"], await _profile.TitlesOnDiskAsync());
        Assert.Equal(
            "a damaged file\n",
            File.ReadAllText(Path.Combine(
                _profile.Folder, "damaged", "2026-12-22_14-30-00+0100", "payload.json")));
    }
}
