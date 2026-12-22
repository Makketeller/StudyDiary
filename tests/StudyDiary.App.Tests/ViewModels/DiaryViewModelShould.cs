// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class DiaryWindowViewModelShould
{
    // 00:30 at +02:00: still the 8th in UTC, so a day taken from UTC is wrong.
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));


    [Fact]
    public async Task PutAnEntryThatCameBackWhereItWas()
    {
        var oldest = AnEntry("Oldest", new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero));
        var middle = AnEntry("Middle", new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero));
        var newest = AnEntry("Newest", new DateTimeOffset(2026, 10, 3, 9, 0, 0, TimeSpan.Zero));
        var keeper = new FakeDiaryKeeper();
        keeper.Copies.Add(new KeptCopy(BackupFile.At("/2026-10-02_10-00-00+0000.zip"), "Backup"));
        keeper.LostEntries.Add(new LostEntryOffer(middle, () => Task.CompletedTask));
        var diary = await ADiary(new InMemoryEntryStore([newest, oldest]), keeper);
        await diary.OpenYourDataAsync();
        var yourData = diary.YourData!;
        yourData.Copies.Selected = yourData.Copies.Rows[0];
        await yourData.FindLostEntriesAsync();
        yourData.SelectedLostEntry = yourData.LostEntries[0];

        await yourData.BringBackAsync();

        Assert.Equal(
            new[] { "Newest", "Middle", "Oldest" },
            diary.Entries.Select(entry => entry.Title));
    }

    [Fact]
    public async Task ShowYourDataInPlaceOfTheListUntilItIsFinished()
    {
        var diary = await AnEmptyDiary();

        await diary.OpenYourDataAsync();
        Assert.False(diary.IsBrowsing);

        diary.YourData!.Finish();
        Assert.True(diary.IsBrowsing);
        Assert.Null(diary.YourData);
    }

    [Fact]
    public async Task ListEntriesNewestFirst()
    {
        var oldest = AnEntry("Oldest", new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero));
        var middle = AnEntry("Middle", new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero));
        var newest = AnEntry("Newest", new DateTimeOffset(2026, 10, 3, 9, 0, 0, TimeSpan.Zero));

        var diary = await ADiary(new InMemoryEntryStore([middle, newest, oldest]));

        Assert.Equal(
            new[] { "Newest", "Middle", "Oldest" },
            diary.Entries.Select(entry => entry.Title));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData("", "   ")]
    [InlineData("   ", "")]
    public async Task RefuseToAddAnEntryWithNeitherTitleNorBody(string title, string body)
    {
        var diary = await AnEmptyDiary();

        diary.NewTitle = title;
        diary.NewBody = body;

        Assert.False(diary.CanAddEntry);
    }

    [Theory]
    [InlineData("Q", "")]
    [InlineData("", "A")]
    [InlineData("Q", "A")]
    public async Task AllowAddingAnEntryWithAtLeastOneOfTitleOrBody(string title, string body)
    {
        var diary = await AnEmptyDiary();

        diary.NewTitle = title;
        diary.NewBody = body;

        Assert.True(diary.CanAddEntry);
    }

    [Theory]
    [InlineData("Q", "")]
    [InlineData("", "A")]
    public async Task AnnounceThatAddingBecamePossible(string title, string body)
    {
        var diary = await AnEmptyDiary();
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        diary.NewTitle = title;
        diary.NewBody = body;

        Assert.Contains(nameof(DiaryViewModel.CanAddEntry), announced);
    }

    [Fact]
    public async Task PutANewEntryAtTheTop()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Older", Now.AddDays(-1))]));
        diary.NewTitle = "New";

        await diary.AddEntryAsync();

       Assert.Equal(new[] { "New", "Older" }, diary.Entries.Select(entry => entry.Title));
    }

    [Fact]
    public async Task KeepANewEntryInTheStore()
    {
        var store = new InMemoryEntryStore([]);
        var diary = await ADiary(store);
        diary.NewTitle = "Q";

        await diary.AddEntryAsync();

        var kept = Assert.Single(await store.GetAllAsync());
        Assert.Equal(diary.Entries[0].Id, kept.Id);
    }

    [Fact]
    public async Task ClearTheBoxesOnceAnEntryIsAdded()
    {
        var diary = await AnEmptyDiary();
        diary.NewTitle = "Q";
        diary.NewBody = "A";
        diary.NewTags = "chemistry";

        await diary.AddEntryAsync();

        Assert.Equal("", diary.NewTitle);
        Assert.Equal("", diary.NewBody);
        Assert.Equal("", diary.NewTags);
    }


    [Fact]
    public async Task KeepANewEntrysTags()
    {
        var store = new InMemoryEntryStore([]);
        var diary = await ADiary(store);
        diary.NewTitle = "Q";
        diary.NewTags = "#chemistry, exam-january";

        await diary.AddEntryAsync();

        var kept = Assert.Single(await store.GetAllAsync());
        Assert.Equal([new Tag("chemistry"), new Tag("exam-january")], kept.Tags);
    }

    [Fact]
    public async Task NotCountTagsAsSomethingToAdd()
    {
        var diary = await AnEmptyDiary();

        diary.NewTags = "chemistry";

        Assert.False(diary.CanAddEntry);
    }

    [Fact]
    public async Task DateANewEntryByTheLocalDay()
    {
        var diary = await AnEmptyDiary();
        diary.NewTitle = "Q";

        await diary.AddEntryAsync();

        var entry = Assert.Single(diary.Entries);
        Assert.Equal(new DateOnly(2026, 10, 9), entry.CreatedOn);
        Assert.Equal(Now, entry.CreatedAt);
        Assert.Equal(TimeSpan.FromHours(2), entry.CreatedAt.Offset);
    }

    [Fact]
    public async Task OfferDeleteOnlyOnceAnEntryIsSelected()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        Assert.False(diary.CanDeleteEntry);

        diary.SelectedEntry = diary.Entries[0];

        Assert.True(diary.CanDeleteEntry);
        Assert.Contains(nameof(DiaryViewModel.CanDeleteEntry), announced);
    }

    [Fact]
    public async Task DeleteNothingUntilTheDeleteIsConfirmed()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", Now)]);
        var diary = await ADiary(store);
        diary.SelectedEntry = diary.Entries[0];

        diary.AskToDeleteEntry();

        Assert.True(diary.IsConfirmingDelete);
        Assert.Single(diary.Entries);
        Assert.Single(await store.GetAllAsync());
    }

    [Fact]
    public async Task DeleteTheEntryOnceTheDeleteIsConfirmed()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", Now)]);
        var diary = await ADiary(store);
        diary.SelectedEntry = diary.Entries[0];
        diary.AskToDeleteEntry();

        await diary.DeleteEntryAsync();

        Assert.Empty(diary.Entries);
        Assert.Empty(await store.GetAllAsync());
        Assert.False(diary.IsConfirmingDelete);
    }

    [Fact]
    public async Task KeepTheEntryWhenTheDeleteIsCancelled()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", Now)]);
        var diary = await ADiary(store);
        diary.SelectedEntry = diary.Entries[0];
        diary.AskToDeleteEntry();

        diary.CancelDelete();

        Assert.False(diary.IsConfirmingDelete);
        Assert.Single(await store.GetAllAsync());
    }

    [Fact]
    public async Task DropTheQuestionWhenTheSelectionChanges()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddDays(-1))]));
        diary.SelectedEntry = diary.Entries[0];
        diary.AskToDeleteEntry();

        diary.SelectedEntry = diary.Entries[1];

        Assert.False(diary.IsConfirmingDelete);
    }

    [Fact]
    public async Task OfferEditOnlyOnceAnEntryIsSelected()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        Assert.False(diary.CanEditEntry);

        diary.SelectedEntry = diary.Entries[0];

        Assert.True(diary.CanEditEntry);
        Assert.Contains(nameof(DiaryViewModel.CanEditEntry), announced);
    }

    [Fact]
    public async Task EditTheSelectedEntryInPlaceOfTheList()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        diary.SelectedEntry = diary.Entries[0];

        diary.StartEdit();

        Assert.Equal("Q", diary.Edit?.Title);
        Assert.False(diary.IsBrowsing);
        Assert.Contains(nameof(DiaryViewModel.IsBrowsing), announced);
    }

    [Fact]
    public async Task ReturnToTheListOnceAnEditIsSaved()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        diary.StartEdit();
        diary.Edit!.Title = "New Q";

        await diary.Edit.SaveAsync();

        Assert.Null(diary.Edit);
        Assert.True(diary.IsBrowsing);
        Assert.Same(diary.Entries[0], diary.SelectedEntry);
    }

    [Fact]
    public async Task ReturnToTheListOnceAnEditIsCancelled()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        diary.StartEdit();

        diary.Edit!.Cancel();

        Assert.True(diary.IsBrowsing);
    }

    [Fact]
    public async Task LeaveAnEditedEntryAtItsPlaceInTheList()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddDays(-1)), AnEntry("C", Now.AddDays(-2))]));
        diary.SelectedEntry = diary.Entries[1];
        diary.StartEdit();
        diary.Edit!.Title = "New B";

        await diary.Edit.SaveAsync();

        Assert.Equal(new[] { "A", "New B", "C" }, diary.Entries.Select(entry => entry.Title));
    }

    // An Entry announces nothing itself, so without this the list would go
    // on showing the old words.
    [Fact]
    public async Task TellTheListToDrawAnEditedEntryAgain()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var redrawn = new List<object?>();
        diary.Entries.CollectionChanged += (_, e) => redrawn.Add(e.NewItems?[0]);
        diary.SelectedEntry = diary.Entries[0];
        diary.StartEdit();
        diary.Edit!.Title = "New Q";

        await diary.Edit.SaveAsync();

        Assert.Equal(new object?[] { diary.Entries[0] }, redrawn);
    }

    [Fact]
    public async Task OfferTagsOnlyOnceAnEntryIsSelected()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        Assert.False(diary.CanTagEntry);

        diary.SelectedEntry = diary.Entries[0];

        Assert.True(diary.CanTagEntry);
        Assert.Contains(nameof(DiaryViewModel.CanTagEntry), announced);
    }

    [Fact]
    public async Task PutTheTagsBoxInPlaceOfTheButtons()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        Assert.True(diary.CanChooseAction);

        diary.StartTagging();

        Assert.True(diary.IsBrowsing);
        Assert.False(diary.CanChooseAction);
        Assert.Contains(nameof(DiaryViewModel.CanChooseAction), announced);
    }

    [Fact]
    public async Task PutTheDeleteQuestionInPlaceOfTheButtons()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        diary.AskToDeleteEntry();

        Assert.False(diary.CanChooseAction);
        Assert.Contains(nameof(DiaryViewModel.CanChooseAction), announced);
    }

    [Fact]
    public async Task DrawATaggedEntryAgainAtItsPlaceInTheList()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddDays(-1)), AnEntry("C", Now.AddDays(-2))]));
        var redrawn = new List<object?>();
        diary.Entries.CollectionChanged += (_, e) => redrawn.Add(e.NewItems?[0]);
        diary.SelectedEntry = diary.Entries[1];
        diary.StartTagging();
        diary.Tagging!.Tags = "chemistry";

        await diary.Tagging.SaveAsync();

        Assert.Null(diary.Tagging);
        Assert.Equal(new[] { "A", "B", "C" }, diary.Entries.Select(entry => entry.Title));
        Assert.Equal(new object?[] { diary.Entries[1] }, redrawn);
        Assert.Same(diary.Entries[1], diary.SelectedEntry);
    }

    [Fact]
    public async Task CloseTheTagsBoxWhenTheSelectionChanges()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddDays(-1))]));
        diary.SelectedEntry = diary.Entries[0];
        diary.StartTagging();

        diary.SelectedEntry = diary.Entries[1];

        Assert.Null(diary.Tagging);
    }

    [Fact]
    public async Task CloseTheTagsBoxWhenAReviewStarts()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        diary.StartTagging();

        diary.StartReview();

        Assert.Null(diary.Tagging);
    }

    private static Entry AnEntry(string title, DateTimeOffset createdAt) =>
        Entry.Create(title, "Body", DateOnly.FromDateTime(createdAt.DateTime), createdAt);

    private static Task<DiaryViewModel> ADiary(
        InMemoryEntryStore store, FakeDiaryKeeper? keeper = null) =>
        DiaryViewModel.LoadAsync(
            store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), keeper ?? new FakeDiaryKeeper(), new FakeFilePicker());

    private static Task<DiaryViewModel> AnEmptyDiary() => ADiary(new InMemoryEntryStore([]));
}
