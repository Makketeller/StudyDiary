// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Scheduling;
using System.Text.Json.Nodes;

namespace StudyDiary.Data.Tests;

/// <summary>
/// What <see cref="JsonEntryStore"/> does with copies of the diary beyond
/// putting one back: lost entries, changes made outside the app, and one
/// thing written at a time.
/// </summary>
public class JsonEntryStoreRecoveryShould : IDisposable
{
    private static readonly ReviewRecord Review =
        new(new DateOnly(2026, 10, 20), ReviewOutcome.Pass, 2, 3, IsPractice: true);

    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private string BackupPath => Path.Combine(_profile.Chosen, "backup.zip");

    private void EditPayload(Action<JsonArray> edit)
    {
        var payload = JsonNode.Parse(File.ReadAllText(_profile.PayloadPath))!;
        edit(payload["entries"]!.AsArray());
        File.WriteAllText(_profile.PayloadPath, payload.ToJsonString());
    }

    [Fact]
    public async Task FindOnlyTheEntriesThatAreGone()
    {
        var store = await _profile.CreateWithAsync("Phonons", "Magnons");
        await store.BackUpAsync(BackupPath);
        var entries = await store.GetAllAsync();
        await store.DeleteAsync(entries[0].Id);
        entries[1].Edit("Magnons, edited", "", TestProfile.Start);
        await store.UpdateAsync(entries[1]);

        var lost = await store.FindLostEntriesAsync(BackupFile.At(BackupPath));

        Assert.Equal("Phonons", Assert.Single(lost).Entry.Title);
    }

    [Fact]
    public async Task BringALostEntryBackAsItWas()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var entry = (await store.GetAllAsync())[0];
        await store.AppendReviewAsync(entry.Id, Review);
        var before = JsonNode.Parse(File.ReadAllText(_profile.PayloadPath))!["entries"]![0];
        await store.DeleteAsync(entry.Id);
        await store.AddAsync(TestProfile.AnEntry("Written since"));
        var copy = Assert.Single(
            DiaryCopies.Recovery(_profile.Folder).SkipLast(2).TakeLast(1));

        await store.BringBackAsync(Assert.Single(await store.FindLostEntriesAsync(copy)));

        Assert.Equal(["Written since", "Phonons"], await _profile.TitlesOnDiskAsync());
        var after = JsonNode.Parse(File.ReadAllText(_profile.PayloadPath))!["entries"]![1];
        Assert.True(JsonNode.DeepEquals(before, after));
    }

    [Fact]
    public async Task RefuseToBringBackAnEntryTwice()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.BackUpAsync(BackupPath);
        await store.DeleteAsync((await store.GetAllAsync())[0].Id);
        var lost = Assert.Single(await store.FindLostEntriesAsync(BackupFile.At(BackupPath)));
        await store.BringBackAsync(lost);

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.BringBackAsync(lost));
    }

    [Fact]
    public async Task ReportNoChangeWhenItMadeTheLastSave()
    {
        await _profile.CreateWithAsync("Phonons");

        Assert.Null((await _profile.OpenAsync()).Change);
    }

    [Fact]
    public async Task ReportHowManyEntriesWereChangedOutsideIt()
    {
        await _profile.CreateWithAsync("Phonons", "Magnons", "Excitons", "Polarons");
        EditPayload(entries =>
        {
            entries.RemoveAt(0);
            entries.RemoveAt(0);
            entries[0]!["title"] = "Edited by hand";
            var added = entries[1]!.DeepClone();
            added["id"] = Guid.NewGuid();
            entries.Add(added);
        });

        Assert.Equal(
            new OutsideChange(
                Entries: new(Gone: 2, Added: 1, Changed: 1),
                DayLogs: new(Gone: 0, Added: 0, Changed: 0),
                Papers: new(Gone: 0, Added: 0, Changed: 0)),
            (await _profile.OpenAsync()).Change);
    }

    [Fact]
    public async Task ReportNoChangeWhenOnlyTheSpacingDiffers()
    {
        await _profile.CreateWithAsync("Phonons");
        EditPayload(_ => { });

        Assert.Null((await _profile.OpenAsync()).Change);
    }

    [Fact]
    public async Task ReportNoChangeAgainAfterTheNextSave()
    {
        await _profile.CreateWithAsync("Phonons", "Magnons");
        EditPayload(entries => entries.RemoveAt(0));
        await (await _profile.OpenAsync()).Store.AddAsync(TestProfile.AnEntry());

        Assert.Null((await _profile.OpenAsync()).Change);
    }

    [Fact]
    public async Task KeepEveryChangeWhenManyAreAskedForAtOnce()
    {
        var store = await _profile.CreateAsync();
        var titles = Enumerable.Range(1, 20).Select(i => $"Entry {i}").ToArray();

        await Task.WhenAll(titles.Select(title => store.AddAsync(TestProfile.AnEntry(title))));

        Assert.Equal(titles, await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task RefuseToSaveOnceItIsClosed()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.CloseAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => store.AddAsync(TestProfile.AnEntry()));

        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
    }

    // The hour that comes twice, once a year (STATUS had it as a limit). The
    // later copy is named for an earlier time.
    [Fact]
    public async Task OfferTheLaterCopyWhenTheClocksHaveGoneBack()
    {
        await _profile.CreateWithAsync("Phonons");
        var recovery = Path.Combine(_profile.Folder, "recovery");
        var copies = Directory.GetDirectories(recovery).Order().ToArray();
        Directory.Move(copies[0], Path.Combine(recovery, "2026-10-25_02-50-00+0200"));
        Directory.Move(copies[1], Path.Combine(recovery, "2026-10-25_02-10-00+0100"));
        File.WriteAllText(_profile.PayloadPath, "broken");

        var damaged = Assert.IsType<OpenOutcome.Damaged>(
            await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock));

        Assert.Equal(new DateTime(2026, 10, 25, 2, 10, 0), damaged.NewestPassingCopy!.TakenAt);
    }
}
