// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using System.Text.Json.Nodes;

namespace StudyDiary.Data.Tests;

/// <summary>The daily log through the JSON store and its files.</summary>
public class DayLogStoreShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private static DayLog APost(string body = "Aligned the laser.") =>
        DayLog.Create(body, new DateOnly(2026, 12, 22), TestProfile.Start);

    private async Task<IReadOnlyList<DayLog>> PostsOnDiskAsync() =>
        await (await _profile.OpenAsync()).Store.GetDayLogsAsync();

    private void EditPosts(Action<JsonArray> edit)
    {
        var root = JsonNode.Parse(File.ReadAllText(_profile.PayloadPath))!;
        edit(root["dayLogs"]!.AsArray());
        File.WriteAllText(_profile.PayloadPath, root.ToJsonString());
    }

    [Fact]
    public async Task KeepEveryPartOfAPost()
    {
        var post = new DayLog(
            Guid.NewGuid(), "The zero is *gone*.\n\n- good day", new DateOnly(2026, 12, 22),
            new DateTimeOffset(2026, 12, 23, 0, 5, 0, TimeSpan.FromHours(1)),
            TestProfile.Start.AddDays(4));
        await (await _profile.CreateAsync()).AddDayLogAsync(post);

        var read = Assert.Single(await PostsOnDiskAsync());

        Assert.Equal(post.Id, read.Id);
        Assert.Equal(post.Body, read.Body);
        Assert.Equal(post.CreatedOn, read.CreatedOn);
        Assert.Equal(post.CreatedAt, read.CreatedAt);
        Assert.Equal(post.CreatedAt.Offset, read.CreatedAt.Offset);
        Assert.Equal(post.ModifiedAt, read.ModifiedAt);
    }

    [Fact]
    public async Task SaveAnEditAndADeletion()
    {
        var store = await _profile.CreateAsync();
        var edited = APost("First");
        var deleted = APost("Second");
        await store.AddDayLogAsync(edited);
        await store.AddDayLogAsync(deleted);

        edited.Edit("First, edited", TestProfile.Start.AddHours(1));
        await store.UpdateDayLogAsync(edited);
        await store.DeleteDayLogAsync(deleted.Id);

        Assert.Equal("First, edited", Assert.Single(await PostsOnDiskAsync()).Body);
    }

    [Fact]
    public async Task KeepTheEntriesAndTheLogApart()
    {
        var store = await _profile.CreateWithAsync("Phonons");

        await store.AddDayLogAsync(APost());

        Assert.Equal(["Phonons"], await _profile.TitlesOnDiskAsync());
    }

    [Fact]
    public async Task RefuseAPostItAlreadyHoldsOrDoesNot()
    {
        var store = await _profile.CreateAsync();
        var held = APost();
        await store.AddDayLogAsync(held);

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddDayLogAsync(held));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => store.UpdateDayLogAsync(APost()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => store.DeleteDayLogAsync(Guid.NewGuid()));

        Assert.Single(await PostsOnDiskAsync());
    }

    [Theory]
    [InlineData("id")]
    [InlineData("body")]
    [InlineData("createdOn")]
    [InlineData("createdAt")]
    [InlineData("modifiedAt")]
    public async Task CallAPostWithoutOneOfItsKeysDamaged(string key)
    {
        await (await _profile.CreateAsync()).AddDayLogAsync(APost());
        EditPosts(posts => posts[0]!.AsObject().Remove(key));

        Assert.IsType<OpenOutcome.Damaged>(
            await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("blank")]
    [InlineData("twice")]
    public async Task NameTheImpossiblePost(string damage)
    {
        await (await _profile.CreateAsync()).AddDayLogAsync(APost());
        EditPosts(posts =>
        {
            var second = posts[0]!.DeepClone();
            if (damage == "blank")
            {
                second["id"] = Guid.NewGuid();
                second["body"] = " ";
            }

            posts.Add(damage == "null" ? null : second);
        });

        var damaged = Assert.IsType<OpenOutcome.Damaged>(
            await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock));

        Assert.Equal("$.dayLogs[1]", damaged.Detail.JsonPath);
    }

    [Fact]
    public async Task ReportPostsChangedOutsideIt()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.AddDayLogAsync(APost("First"));
        await store.AddDayLogAsync(APost("Second"));
        EditPosts(posts =>
        {
            posts.RemoveAt(0);
            posts[0]!["body"] = "Edited by hand";
        });

        Assert.Equal(
            new OutsideChange(
                Entries: new(Gone: 0, Added: 0, Changed: 0),
                DayLogs: new(Gone: 1, Added: 0, Changed: 1),
                Papers: new(Gone: 0, Added: 0, Changed: 0)),
            (await _profile.OpenAsync()).Change);
    }

    [Fact]
    public async Task BringTheLogBackWithABackup()
    {
        var store = await _profile.CreateAsync();
        await store.AddDayLogAsync(APost("First"));
        var file = Path.Combine(_profile.Chosen, "mine.zip");
        await store.BackUpAsync(file);
        await store.AddDayLogAsync(APost("Second"));
        await store.CloseAsync();

        await JsonEntryStore.RestoreAsync(_profile.Folder, BackupFile.At(file), _profile.Clock);

        Assert.Equal("First", Assert.Single(await PostsOnDiskAsync()).Body);
    }

    [Fact]
    public async Task BackUpADiaryThatHoldsOnlyALog()
    {
        var store = await _profile.CreateAsync();
        await store.AddDayLogAsync(APost());

        await store.BackUpAutomaticallyAsync(_profile.Chosen);

        Assert.NotNull(store.NewestAutomaticBackup(_profile.Chosen));
    }

    // Exporting

    [Fact]
    public async Task ExportTheLogAsOneFileForEachDay()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.AddDayLogAsync(APost());
        await store.AddDayLogAsync(
            DayLog.Create("Another day.", new DateOnly(2026, 12, 24), TestProfile.Start.AddDays(2)));

        var folder = await store.ExportLogAsync(_profile.Chosen);

        Assert.StartsWith("StudyDiary daily log ", Path.GetFileName(folder));
        Assert.Equal(
            ["2026-12-22.md", "2026-12-24.md"],
            Directory.GetFiles(folder).Select(path => Path.GetFileName(path)).Order());
    }

    [Fact]
    public async Task ExportTheImagesOfThePosts()
    {
        var store = await _profile.CreateAsync();
        var image = await _profile.AddImageAsync();
        await store.AddDayLogAsync(APost($"![plot.png]({image})"));

        var folder = await store.ExportLogAsync(_profile.Chosen);

        Assert.Equal(TestProfile.AnImage(), File.ReadAllBytes(Path.Combine(folder, image)));
    }

    [Fact]
    public async Task LeaveTheLogOutOfTheExportedEntries()
    {
        var store = await _profile.CreateWithAsync("Phonons");
        await store.AddDayLogAsync(APost("Private words"));

        var folder = await store.ExportAsync(_profile.Chosen);

        var file = Assert.Single(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
        Assert.DoesNotContain("Private words", File.ReadAllText(file));
    }

    [Fact]
    public void WriteADaysPostsInTheOrderTheyWereWritten() =>
        Assert.Equal(
            "# Tuesday 22 December 2026\n\n## 14:30\n\nFirst\n\n## 17:15\n\nSecond\n",
            LogExport.TextOf(
                new DateOnly(2026, 12, 22),
                [
                    DayLog.Create("Second", new DateOnly(2026, 12, 22), TestProfile.Start.AddMinutes(165)),
                    DayLog.Create("First", new DateOnly(2026, 12, 22), TestProfile.Start),
                ]));
}
