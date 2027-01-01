// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>What was typed stays when the disk refuses it (DESIGN §7).</summary>
public class FailedSaveShould : PaperTests
{
    private static readonly IOException Full = new("No space left on device.");

    private static readonly string Says =
        "This couldn't be saved, so your words are still here. The computer says: No space left on device.";

    [Fact]
    public async Task KeepTheWordsOfANewEntryUntilItCanBeSaved()
    {
        var store = new InMemoryEntryStore([]) { Trouble = Full };
        var diary = await ADiary(store);
        diary.StartNewEntry();
        var writing = diary.Writing!;
        (writing.Title, writing.Body, writing.Tags) = ("Q", "A", "films");

        await writing.SaveAsync();

        Assert.Same(writing, diary.Writing);
        Assert.Equal(("Q", "A", "films"), (writing.Title, writing.Body, writing.Tags));
        Assert.Equal(Says, writing.Problem);
        Assert.True(writing.CanSave);
        Assert.Empty(diary.Entries);

        store.Trouble = null;
        await writing.SaveAsync();

        Assert.Null(diary.Writing);
        Assert.Null(writing.Problem);
        Assert.Equal("Q", Assert.Single(diary.Entries).Title);
    }

    [Fact]
    public async Task LeaveAnEntryAsItIsWhenAnEditCannotBeSaved()
    {
        var store = new InMemoryEntryStore([AnEntry("Q")]) { Trouble = Full };
        var diary = await ADiary(store);
        var entry = diary.SelectedEntry = diary.Entries[0];
        diary.StartEdit();
        var writing = diary.Writing!;
        (writing.Title, writing.Tags) = ("Q, but better", "films");

        await writing.SaveAsync();

        Assert.Same(writing, diary.Writing);
        Assert.Equal("Q, but better", writing.Title);
        Assert.Equal(Says, writing.Problem);
        Assert.Equal("Q", entry.Title);
        Assert.Empty(entry.Tags);
        Assert.Null(entry.ModifiedAt);

        store.Trouble = null;
        await writing.SaveAsync();

        Assert.Null(diary.Writing);
        Assert.Equal("Q, but better", Assert.Single(diary.Entries).Title);
        Assert.Equal("Q, but better", Assert.Single(await store.GetAllAsync()).Title);
    }

    [Fact]
    public async Task KeepTheWordsOfALogPost()
    {
        var store = new InMemoryEntryStore([]) { Trouble = Full };
        var diary = await ADiary(store);
        diary.DailyLog.Write();
        var writing = diary.DailyLog.Writing!;
        writing.Body = "It snowed.";

        await writing.SaveAsync();

        Assert.Equal("It snowed.", diary.DailyLog.Writing?.Body);
        Assert.Equal(Says, writing.Problem);

        store.Trouble = null;
        await writing.SaveAsync();
        store.Trouble = Full;
        Assert.Single(diary.DailyLog.Posts).Edit();
        var editing = diary.Writing!;
        editing.Body = "It snowed all day.";

        await editing.SaveAsync();

        Assert.Equal("It snowed all day.", diary.Writing?.Body);
        Assert.Equal("It snowed.", Assert.Single(await store.GetDayLogsAsync()).Body);
    }

    [Fact]
    public async Task KeepWhatWasWrittenAboutAPaper()
    {
        var store = new InMemoryEntryStore([]) { Trouble = Full };
        var closed = 0;
        var sheet = new PaperSheetViewModel(
            null, store, Files, TimeProvider.System, _ => { }, closed: () => closed++) { Title = "Edge" };

        await sheet.SaveAsync();

        Assert.Equal((0, "Edge", Says), (closed, sheet.Title, sheet.Problem));

        store.Trouble = null;
        await sheet.SaveAsync();

        Assert.Equal(1, closed);
        Assert.Single(await store.GetPapersAsync());
    }

    [Fact]
    public async Task SaveOnceHoweverOftenSaveIsPressed()
    {
        var disk = new TaskCompletionSource();
        var store = new InMemoryEntryStore([]) { Until = disk.Task };
        var diary = await ADiary(store);
        diary.StartNewEntry();
        var writing = diary.Writing!;
        writing.Title = "Q";

        var first = writing.SaveAsync();
        await writing.SaveAsync();
        writing.Cancel();
        Assert.Same(writing, diary.Writing);
        disk.SetResult();
        await first;

        Assert.Null(diary.Writing);
        Assert.Single(await store.GetAllAsync());
    }

    // A bug is no reason to go on: what the app shows may then be wrong.
    [Fact]
    public async Task LeaveABugToTheLastResort()
    {
        var diary = await ADiary(new InMemoryEntryStore([]) { Trouble = new InvalidOperationException() });
        diary.StartNewEntry();
        diary.Writing!.Title = "Q";

        await Assert.ThrowsAsync<InvalidOperationException>(() => diary.Writing.SaveAsync());
    }
}
