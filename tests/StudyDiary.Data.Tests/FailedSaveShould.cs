// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Data.Tests;

/// <summary>What the disk refused is not kept in memory either (DESIGN §7).</summary>
public class FailedSaveShould : IDisposable
{
    private readonly TestProfile _profile = new();

    // A folder where the save wants to write its file stops it on every system.
    private string Obstacle => _profile.PayloadPath + ".tmp";

    public void Dispose() => _profile.Dispose();

    [Fact]
    public async Task NotSaveARefusedEntryBesideTheSecondTry()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await RefuseAsync(() => store.AddAsync(TestProfile.AnEntry("Magnons")));

        Assert.Equal(["Phonons"], (await store.GetAllAsync()).Select(entry => entry.Title));
        await store.AddAsync(TestProfile.AnEntry("Magnons"));

        Assert.Equal(["Phonons", "Magnons"], await TitlesOnDiskAsync());
    }

    [Fact]
    public async Task KeepAnEntryAsItWasBeforeARefusedEdit()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        var changed = (await store.GetAllAsync()).Single();
        changed.Edit("Magnons", "", TestProfile.Start);
        await RefuseAsync(() => store.UpdateAsync(changed));

        await store.AddAsync(TestProfile.AnEntry("Plasmons"));

        Assert.Equal(["Phonons", "Plasmons"], await TitlesOnDiskAsync());
    }

    [Fact]
    public async Task DoTheSameForTheLogAndPapers()
    {
        var store = await _profile.CreateAsync();
        var post = DayLog.Create("It snowed.", new DateOnly(2026, 12, 22), TestProfile.Start);
        var paper = TestProfile.APaper();
        await RefuseAsync(() => store.AddDayLogAsync(post));
        await RefuseAsync(() => store.AddPaperAsync(paper));

        await store.AddDayLogAsync(post);
        await store.AddPaperAsync(paper);
        post.Edit("It rained.", TestProfile.Start);
        paper.Edit("Another title", null, null);
        await RefuseAsync(() => store.UpdateDayLogAsync(post));
        await RefuseAsync(() => store.UpdatePaperAsync(paper));

        Assert.Equal("It snowed.", Assert.Single(await store.GetDayLogsAsync()).Body);
        Assert.Equal("Edge transport", Assert.Single(await store.GetPapersAsync()).Title);
    }

    private async Task RefuseAsync(Func<Task> save)
    {
        Directory.CreateDirectory(Obstacle);
        var trouble = await Record.ExceptionAsync(save);
        Directory.Delete(Obstacle);

        Assert.True(trouble is IOException or UnauthorizedAccessException, $"{trouble}");
    }

    private async Task<IEnumerable<string>> TitlesOnDiskAsync()
    {
        var opened = Assert.IsType<OpenOutcome.Opened>(await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock));
        return (await opened.Store.GetAllAsync()).Select(entry => entry.Title);
    }
}
