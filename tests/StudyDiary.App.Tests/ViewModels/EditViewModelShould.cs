// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class EditViewModelShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 0, 30, 0, TimeSpan.FromHours(1));

    private readonly Entry _entry = Entry.Create(
        "Q", "A", new DateOnly(2026, 10, 9),
        new DateTimeOffset(2026, 10, 9, 9, 0, 0, TimeSpan.Zero));
    private readonly InMemoryEntryStore _store;

    public EditViewModelShould() => _store = new InMemoryEntryStore([_entry]);

    [Fact]
    public async Task StartFromTheEntrysOwnWords()
    {
        var edit = await AnEdit();

        Assert.Equal("Q", edit.Title);
        Assert.Equal("A", edit.Body);
    }

    [Fact]
    public async Task LeaveTheEntryAloneUntilItIsSaved()
    {
        var edit = await AnEdit();

        edit.Title = "New Q";
        edit.Body = "New A";

        Assert.Equal("Q", _entry.Title);
        Assert.Equal("A", _entry.Body);
    }

    [Fact]
    public async Task SayWhetherCancellingWouldLoseWords()
    {
        var edit = await AnEdit();
        Assert.False(edit.CancelLosesWords);

        edit.Body = "New A";

        Assert.True(edit.CancelLosesWords);
    }

    [Fact]
    public async Task KeepTheNewWordsInTheStore()
    {
        var edit = await AnEdit();
        edit.Title = "New Q";
        edit.Body = "New A";

        await edit.SaveAsync();

        var kept = Assert.Single(await _store.GetAllAsync());
        Assert.Equal("New Q", kept.Title);
        Assert.Equal("New A", kept.Body);
        Assert.Equal(nameof(InMemoryEntryStore.UpdateAsync), Assert.Single(_store.Calls));
    }

    [Theory]
    [InlineData("New Q", "A")]
    [InlineData("Q", "New A")]
    public async Task DateTheEditByTheClock(string title, string body)
    {
        var edit = await AnEdit();
        edit.Title = title;
        edit.Body = body;

        await edit.SaveAsync();

        Assert.Equal(Now, _entry.ModifiedAt);
        Assert.Equal(TimeSpan.FromHours(1), _entry.ModifiedAt?.Offset);
    }

    [Fact]
    public async Task StartFromTheEntrysOwnTags()
    {
        _entry.SetTags([new Tag("chemistry"), new Tag("exam-january")]);

        Assert.Equal("chemistry exam-january", (await AnEdit()).Tags);
    }

    [Fact]
    public async Task KeepTheNewTagsWithTheNewWords()
    {
        var edit = await AnEdit();
        edit.Title = "New Q";
        edit.Tags = "chemistry";

        await edit.SaveAsync();

        Assert.Equal("New Q", _entry.Title);
        Assert.Equal([new Tag("chemistry")], _entry.Tags);
        Assert.Equal(nameof(InMemoryEntryStore.UpdateAsync), Assert.Single(_store.Calls));
    }

    [Fact]
    public async Task NotDateAChangeOfTagsAsAnEdit()
    {
        var edit = await AnEdit();
        edit.Tags = "chemistry";

        await edit.SaveAsync();

        Assert.Equal([new Tag("chemistry")], _entry.Tags);
        Assert.Null(_entry.ModifiedAt);
        Assert.Single(_store.Calls);
    }

    [Fact]
    public async Task SaveNothingWhenNoWordChanged()
    {
        await (await AnEdit()).SaveAsync();

        Assert.Empty(_store.Calls);
        Assert.Null(_entry.ModifiedAt);
    }

    [Fact]
    public async Task ChangeNothingWhenCancelled()
    {
        var edit = await AnEdit();
        edit.Title = "New Q";
        edit.Tags = "chemistry";

        edit.Cancel();

        Assert.Equal("Q", _entry.Title);
        Assert.Empty(_entry.Tags);
        Assert.Null(_entry.ModifiedAt);
        Assert.Empty(_store.Calls);
    }

    [Theory]
    [InlineData("", "", false)]
    [InlineData("   ", "\n", false)]
    [InlineData("Q", "", true)]
    [InlineData("", "A", true)]
    public async Task OfferToSaveOnlyWithATitleOrABody(string title, string body, bool canSave)
    {
        var edit = await AnEdit();

        edit.Title = title;
        edit.Body = body;

        Assert.Equal(canSave, edit.CanSave);
    }

    [Fact]
    public async Task AnnounceThatSavingBecameImpossible()
    {
        var edit = await AnEdit();
        edit.Title = "";
        var announced = new List<string?>();
        edit.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        edit.Body = "";

        Assert.Contains(nameof(EditViewModel.CanSave), announced);
    }

    // Made the way the app makes one: by the diary, for its selected entry.
    private async Task<EditViewModel> AnEdit()
    {
        var diary = await DiaryViewModel.LoadAsync(
            _store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());
        diary.SelectedEntry = _entry;
        diary.StartEdit();

        return Assert.IsType<EditViewModel>(diary.Writing);
    }
}
