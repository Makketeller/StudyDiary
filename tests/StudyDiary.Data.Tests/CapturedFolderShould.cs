// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;
using System.IO.Compression;

namespace StudyDiary.Data.Tests;

/// <summary>
/// Quick capture from both sides: what its window leaves, and what the diary
/// makes of it.
/// </summary>
public class CapturedFolderShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private CapturedFolder Captures => new(_profile.Folder);

    private string FolderPath => Path.Combine(_profile.Folder, "captured");

    // Written at half past midnight, when it is still the day before in UTC.
    private static readonly DateTimeOffset AtNight = new(2026, 12, 20, 0, 30, 0, TimeSpan.FromHours(1));

    private static Entry AThought(string body = "The gap closes at 12 K?", DateTimeOffset? at = null) =>
        Entry.Create("", body, DateOnly.FromDateTime((at ?? AtNight).DateTime), at ?? AtNight);

    private static readonly UnfinishedCapture Unfinished = new("Why ψ?", "physics", "ψ is not", "A long d");

    [Fact]
    public async Task BecomeAnEntryOfTheDayItWasWritten()
    {
        var store = await _profile.CreateAsync();
        var thought = AThought();
        await Captures.KeepAsync(thought);

        var taken = await store.TakeInCapturedAsync();

        var shown = Assert.Single(taken.Entries);
        var saved = Assert.Single(await (await _profile.OpenAsync()).Store.GetAllAsync());
        foreach (var entry in new[] { shown, saved })
        {
            Assert.Equal(thought.Id, entry.Id);
            Assert.Equal("", entry.Title);
            Assert.Equal(thought.Body, entry.Body);
            Assert.Equal(new DateOnly(2026, 12, 20), entry.CreatedOn);
            Assert.Equal(AtNight, entry.CreatedAt);
            Assert.Equal(new ReviewState(1, new DateOnly(2026, 12, 20)), entry.ReviewState);
        }
    }

    [Fact]
    public async Task BringItsQuestionAndTagsAlong()
    {
        var store = await _profile.CreateAsync();
        var thought = Entry.Create("Why ψ?", "", new DateOnly(2026, 12, 20), AtNight);
        thought.SetTags([new Tag("physics"), new Tag("lab")]);
        await Captures.KeepAsync(thought);

        var entry = Assert.Single((await store.TakeInCapturedAsync()).Entries);

        Assert.Equal("Why ψ?", entry.Title);
        Assert.Equal(["physics", "lab"], entry.Tags.Select(tag => tag.Name));
    }

    [Fact]
    public async Task BecomeAPostInTheDailyLogWhenItIsOne()
    {
        var store = await _profile.CreateAsync();
        var post = DayLog.Create("A long day", new DateOnly(2026, 12, 19), AtNight);
        await Captures.KeepAsync(post);

        var taken = await store.TakeInCapturedAsync();

        Assert.Empty(taken.Entries);
        var shown = Assert.Single(taken.Posts);
        var saved = Assert.Single(await (await _profile.OpenAsync()).Store.GetDayLogsAsync());
        foreach (var one in new[] { shown, saved })
        {
            Assert.Equal(post.Id, one.Id);
            Assert.Equal("A long day", one.Body);
            Assert.Equal(new DateOnly(2026, 12, 19), one.CreatedOn);
            Assert.Equal(AtNight, one.CreatedAt);
        }
        Assert.Empty((await store.TakeInCapturedAsync()).Posts);
    }

    [Fact]
    public async Task OpenWithoutWordsWhenTheUnfinishedOnesCannotBeRead()
    {
        await Captures.KeepUnfinishedAsync(Unfinished);
        await File.WriteAllTextAsync(
            Path.Combine(FolderPath, "unfinished.json"), "half a fi", TestContext.Current.CancellationToken);

        Assert.Equal(UnfinishedCapture.None, await Captures.TakeUnfinishedAsync());
    }

    [Fact]
    public async Task BeTakenInOnce()
    {
        var store = await _profile.CreateAsync();
        await Captures.KeepAsync(AThought());

        await store.TakeInCapturedAsync();

        Assert.Empty(Directory.GetFiles(FolderPath));
        Assert.Empty((await store.TakeInCapturedAsync()).Entries);
    }

    [Fact]
    public async Task NotBringASecondOfAThoughtTheDiaryAlreadyHolds()
    {
        var store = await _profile.CreateAsync();
        var thought = AThought();
        await store.AddAsync(thought);
        await Captures.KeepAsync(thought);

        Assert.Empty((await store.TakeInCapturedAsync()).Entries);

        Assert.Single(await store.GetAllAsync());
        Assert.Empty(Directory.GetFiles(FolderPath));
    }

    [Fact]
    public async Task ComeOldestFirst()
    {
        var store = await _profile.CreateAsync();
        await Captures.KeepAsync(AThought("second", AtNight.AddHours(2)));
        await Captures.KeepAsync(AThought("third", AtNight.AddHours(3)));
        await Captures.KeepAsync(AThought("first", AtNight.AddHours(1)));

        var taken = await store.TakeInCapturedAsync();

        Assert.Equal(["first", "second", "third"], taken.Entries.Select(entry => entry.Body));
    }

    // The window can be used before the app has ever made a diary.
    [Fact]
    public async Task WaitForADiaryThatIsNotThereYet()
    {
        await Captures.KeepAsync(AThought());

        Assert.IsType<OpenOutcome.NoProfile>(await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock));
        var store = await _profile.CreateAsync();

        Assert.Single((await store.TakeInCapturedAsync()).Entries);
    }

    [Theory]
    [InlineData("half a fi")]
    [InlineData("null")]
    [InlineData("""{ "id": "6f1c1f0e-0000-0000-0000-000000000001", "isLogPost": false, "title": "", "tags": [], "body": " ", "createdOn": "2026-12-20", "createdAt": "2026-12-20T00:30:00+01:00" }""")]
    [InlineData("""{ "id": "6f1c1f0e-0000-0000-0000-000000000001", "isLogPost": true, "title": "", "tags": [], "body": " ", "createdOn": "2026-12-20", "createdAt": "2026-12-20T00:30:00+01:00" }""")]
    [InlineData("""{ "id": "6f1c1f0e-0000-0000-0000-000000000001", "isLogPost": false, "title": "", "tags": [], "createdOn": "2026-12-20", "createdAt": "2026-12-20T00:30:00+01:00" }""")]
    public async Task LeaveAFileThatHoldsNoThoughtAndNameIt(string content)
    {
        var store = await _profile.CreateAsync();
        await Captures.KeepAsync(AThought("a good one"));
        var bad = Path.Combine(FolderPath, "bad.json");
        await File.WriteAllTextAsync(bad, content, TestContext.Current.CancellationToken);

        var taken = await store.TakeInCapturedAsync();

        Assert.Equal("a good one", Assert.Single(taken.Entries).Body);
        Assert.Equal([bad], taken.Unreadable);
        Assert.Equal([bad], Directory.GetFiles(FolderPath));
    }

    [Fact]
    public async Task KeepItsImagesWhereTheDiaryHasItsOwn()
    {
        var name = await Captures.Attachments.AddAsync(new MemoryStream(TestProfile.AnImage()));
        await Captures.KeepAsync(AThought($"![Pasted image]({name})"));

        var store = await _profile.CreateAsync();
        await store.TakeInCapturedAsync();

        await using var image = store.Attachments.Open(name!);
        Assert.NotNull(image);
    }

    [Fact]
    public async Task HandOverUnfinishedWordsOnce()
    {
        await Captures.KeepUnfinishedAsync(Unfinished);

        Assert.Equal(Unfinished, await Captures.TakeUnfinishedAsync());
        Assert.Equal(UnfinishedCapture.None, await Captures.TakeUnfinishedAsync());
    }

    [Fact]
    public async Task KeepTheUnfinishedWordsOfTwoWindows()
    {
        await Captures.KeepUnfinishedAsync(new("Q", "a", "one", ""));
        await Captures.KeepUnfinishedAsync(new("", "b", "two", "A long day"));

        Assert.Equal(new("Q", "a b", "one\n\ntwo", "A long day"), await Captures.TakeUnfinishedAsync());
    }

    [Fact]
    public async Task NotMakeAnEntryOfUnfinishedWords()
    {
        var store = await _profile.CreateAsync();
        await Captures.KeepUnfinishedAsync(Unfinished);

        var taken = await store.TakeInCapturedAsync();

        Assert.Empty(taken.Entries);
        Assert.Empty(taken.Unreadable);
        Assert.Equal(Unfinished, await Captures.TakeUnfinishedAsync());
    }

    [Fact]
    public async Task StayOutOfABackupUntilItIsTakenIn()
    {
        var store = await _profile.CreateWithAsync("Q");
        await Captures.KeepAsync(AThought());
        var file = Path.Combine(_profile.Chosen, "backup.zip");

        await store.BackUpAsync(file);

        using var zip = ZipFile.OpenRead(file);
        Assert.DoesNotContain(zip.Entries, entry => entry.FullName.Contains("captured"));
    }
}
