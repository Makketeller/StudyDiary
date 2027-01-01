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
        keeper.LostEntries.Add(new LostEntryOffer(middle, Paper: null, () => Task.CompletedTask));
        var diary = await ADiary(new InMemoryEntryStore([newest, oldest]), keeper);
        diary.OpenYourData();
        await diary.YourData!.OpenLostEntriesAsync();

        await diary.YourData.LostEntries!.Rows[0].BringBackAsync();

        Assert.Equal(
            new[] { "Newest", "Middle", "Oldest" },
            diary.Entries.Select(entry => entry.Title));
    }

    [Fact]
    public async Task PutCapturedThoughtsInOrderAndKeepThePage()
    {
        var oldest = AnEntry("Oldest", new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero));
        var newest = AnEntry("Newest", new DateTimeOffset(2026, 10, 3, 9, 0, 0, TimeSpan.Zero));
        var diary = await ADiary(new InMemoryEntryStore([newest, oldest]));
        diary.SelectedEntry = oldest;

        diary.Show(
        [
            AnEntry("Between", new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero)),
            AnEntry("Just now", new DateTimeOffset(2026, 10, 4, 9, 0, 0, TimeSpan.Zero)),
        ]);

        Assert.Equal(
            new[] { "Just now", "Newest", "Between", "Oldest" },
            diary.Rows.Select(row => row.Entry.Title));
        Assert.Equal(oldest, diary.SelectedEntry);
    }

    [Fact]
    public async Task ShowYourDataBesideTheMenuAndBeginItAfreshEachTime()
    {
        var diary = await AnEmptyDiary();

        diary.OpenYourData();
        var first = diary.YourData;
        Assert.True(diary.ShowsYourData);
        Assert.True(diary.IsBrowsing);

        diary.OpenDailyLog();
        Assert.False(diary.ShowsYourData);
        Assert.Null(diary.YourData);

        diary.OpenYourData();
        Assert.NotSame(first, diary.YourData);
    }

    [Fact]
    public async Task GoBackToTheOverviewFromAPartOfYourData()
    {
        var diary = await AnEmptyDiary();
        diary.OpenYourData();
        diary.YourData!.OpenTextFiles();

        diary.OpenYourData();

        Assert.True(diary.YourData.ShowsOverview);
    }

    // A long backup must be able to say how it went to someone who left.
    [Fact]
    public async Task KeepYourDataWhileABackupIsBeingMade()
    {
        var backup = new TaskCompletionSource();
        var keeper = new FakeDiaryKeeper { BackingUp = backup.Task };
        var diary = await ADiary(
            new InMemoryEntryStore([]), keeper, files: new FakeFilePicker { Choice = "/chosen.zip" });
        diary.OpenYourData();
        var yourData = diary.YourData!;
        var backingUp = yourData.BackUpAsync();

        diary.OpenDailyLog();
        backup.SetResult();
        await backingUp;
        diary.OpenYourData();

        Assert.Same(yourData, diary.YourData);
        Assert.StartsWith("Your diary is backed up", diary.YourData!.OutMessage);
    }

    // Words written while a copy takes the diary's place would be lost.
    [Fact]
    public async Task TakeNothingMoreOnceItIsBeingReplaced()
    {
        var diary = await AnEmptyDiary();
        diary.OpenYourData();

        diary.PutOutOfUse();

        Assert.False(diary.IsBrowsing);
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

    [Fact]
    public async Task PutANewEntryAtTheTop()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Older", Now.AddDays(-1))]));

        await Add(diary, "New");

        Assert.Equal(new[] { "New", "Older" }, diary.Entries.Select(entry => entry.Title));
    }

    [Fact]
    public async Task SelectTheEntryJustAdded()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Older", Now.AddDays(-1))]));

        await Add(diary, "New");

        Assert.Equal("New", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task LayTheWritingSheetOverADiaryThatStaysInSight()
    {
        var diary = await AnEmptyDiary();
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        diary.StartNewEntry();

        Assert.IsType<NewEntryViewModel>(diary.Writing);
        Assert.False(diary.IsBrowsing);
        Assert.True(diary.ShowsDiary);
        Assert.Contains(nameof(DiaryViewModel.IsBrowsing), announced);
    }

    [Fact]
    public async Task StartOnTheNewestEntry()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("Older", Now.AddDays(-1)), AnEntry("Newest", Now)]));

        Assert.Equal("Newest", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task HeadTheFirstEntryOfEachDayWithThatDay()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddMinutes(-10)), AnEntry("C", Now.AddDays(-1)),
             AnEntry("D", Now.AddYears(-1))]));

        Assert.Equal(
            new[] { "Today", null, "Thursday 8 October", "Thursday 9 October 2025" },
            HeadingsOf(diary));
    }

    [Fact]
    public async Task MoveTheHeadingToAnEntryAddedAboveTheOthersOfItsDay()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Older", Now.AddMinutes(-10))]));

        await Add(diary, "New");

        Assert.Equal(new[] { "Today", null }, HeadingsOf(diary));
        Assert.Equal(new[] { "New", "Older" }, diary.Rows.Select(row => row.Title));
    }

    [Fact]
    public async Task PassTheHeadingOnWhenTheFirstEntryOfADayIsDeleted()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddMinutes(-10))]));
        diary.AskToDeleteEntry();

        await diary.DeleteEntryAsync();

        Assert.Equal(new[] { "Today" }, HeadingsOf(diary));
        Assert.Equal("B", Assert.Single(diary.Rows).Title);
    }

    [Fact]
    public async Task NoLongerCallADayTodayOnceItIsYesterday()
    {
        var clock = new ManualTimeProvider(Now);
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddMinutes(-10))]), clock: clock);
        var selected = diary.SelectedEntry;
        clock.Advance(TimeSpan.FromDays(1));

        diary.NoticeANewDay();

        Assert.Equal(new[] { "Friday 9 October", null }, HeadingsOf(diary));
        Assert.Same(selected, diary.SelectedEntry);
    }

    [Fact]
    public async Task SelectAnEntryByItsRow()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddDays(-1))]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        diary.SelectedRow = diary.Rows[1];

        Assert.Same(diary.Entries[1], diary.SelectedEntry);
        Assert.Contains(nameof(DiaryViewModel.SelectedRow), announced);
    }

    [Fact]
    public async Task OpenAndCloseSettingsWithTheSameButton()
    {
        var diary = await AnEmptyDiary();

        diary.ToggleSettings();
        Assert.NotNull(diary.Settings);

        diary.ToggleSettings();
        Assert.Null(diary.Settings);
    }

    [Fact]
    public async Task LeavePuffInTheMenuOutWhileThePageShowsItInLarge()
    {
        var diary = await AnEmptyDiary();
        Assert.Null(diary.MenuPuff);
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await Add(diary, "First");

        Assert.Equal(PuffPose.Perched, diary.MenuPuff);
        Assert.Contains(nameof(DiaryViewModel.MenuPuff), announced);
    }

    [Fact]
    public async Task GivePuffSomethingToDoInEachPlace()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Long ago", Now.AddYears(-1))]));
        diary.DailyLog.Show([DayLog.Create("A line", DateOnly.FromDateTime(Now.AddDays(-1).DateTime), Now.AddDays(-1))]);

        // It sits on the box to write in there.
        diary.OpenDailyLog();
        Assert.Null(diary.MenuPuff);
        diary.DailyLog.ShowEarlier();
        Assert.Equal(PuffPose.Reading, diary.MenuPuff);
        // And on the book, which has the whole window.
        diary.DailyLog.Read();
        Assert.False(diary.ShowsMenu);
        diary.OpenPapers();
        Assert.Null(diary.MenuPuff);
        // It walks on the page there.
        diary.OpenLookBack();
        Assert.Null(diary.MenuPuff);
        diary.OpenSearch();
        Assert.Equal(PuffPose.Searching, diary.MenuPuff);
        diary.OpenYourData();
        Assert.Equal(PuffPose.Asleep, diary.MenuPuff);
        diary.ShowWholeDiary();
        Assert.Equal(PuffPose.Perched, diary.MenuPuff);
    }

    [Fact]
    public async Task SayOnItsEmptyPageWhatItIsFor() =>
        Assert.Contains("a question and its answer", (await AnEmptyDiary()).EmptyPageText);

    [Fact]
    public async Task OpenQuickCaptureFromTheMenu()
    {
        var quickCapture = new FakeQuickCapture();
        var diary = await AnEmptyDiary(quickCapture: quickCapture);

        diary.OpenQuickCapture();

        Assert.Equal(1, quickCapture.TimesOpened);
    }

    [Fact]
    public async Task ShowTheKeysOfQuickCaptureAsTheyAreNow()
    {
        var quickCapture = new FakeQuickCapture { Keys = ShortcutKeys.Suggested };
        var diary = await AnEmptyDiary(quickCapture: quickCapture);

        await diary.LoadCaptureKeysAsync();
        Assert.Equal("Ctrl + Alt + N", diary.CaptureKeys);

        quickCapture.Keys = null;
        await diary.LoadCaptureKeysAsync();
        Assert.Null(diary.CaptureKeys);
    }

    [Fact]
    public async Task CloseSettingsWhenAReviewStarts()
    {
        var diary = await AnEmptyDiary();
        diary.ToggleSettings();

        diary.StartReview();

        Assert.Null(diary.Settings);
        Assert.False(diary.ShowsDiary);
    }

    [Fact]
    public async Task OfferDeleteOnlyOnceAnEntryIsSelected()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        diary.SelectedEntry = null;
        Assert.False(diary.CanDeleteEntry);
        announced.Clear();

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
        diary.SelectedEntry = null;
        Assert.False(diary.CanEditEntry);
        announced.Clear();

        diary.SelectedEntry = diary.Entries[0];

        Assert.True(diary.CanEditEntry);
        Assert.Contains(nameof(DiaryViewModel.CanEditEntry), announced);
    }

    [Fact]
    public async Task EditTheSelectedEntryOnTheWritingSheet()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        diary.SelectedEntry = diary.Entries[0];

        diary.StartEdit();

        Assert.Equal("Q", diary.Writing?.Title);
        Assert.False(diary.IsBrowsing);
        Assert.Contains(nameof(DiaryViewModel.IsBrowsing), announced);
    }

    [Fact]
    public async Task ReturnToTheListOnceAnEditIsSaved()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        diary.StartEdit();
        diary.Writing!.Title = "New Q";

        await diary.Writing.SaveAsync();

        Assert.Null(diary.Writing);
        Assert.True(diary.IsBrowsing);
        Assert.Same(diary.Entries[0], diary.SelectedEntry);
    }

    [Fact]
    public async Task ReturnToTheListOnceAnEditIsCancelled()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.SelectedEntry = diary.Entries[0];
        diary.StartEdit();

        diary.Writing!.Cancel();

        Assert.True(diary.IsBrowsing);
    }

    [Fact]
    public async Task LeaveAnEditedEntryAtItsPlaceInTheList()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("A", Now), AnEntry("B", Now.AddDays(-1)), AnEntry("C", Now.AddDays(-2))]));
        diary.SelectedEntry = diary.Entries[1];
        diary.StartEdit();
        diary.Writing!.Title = "New B";

        await diary.Writing.SaveAsync();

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
        diary.Writing!.Title = "New Q";

        await diary.Writing.SaveAsync();

        Assert.Equal(new object?[] { diary.Entries[0] }, redrawn);
    }

    [Fact]
    public async Task ShowTheNewWordsOfAnEditedEntryOnThePage()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        diary.StartEdit();
        diary.Writing!.Title = "New Q";
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await diary.Writing.SaveAsync();

        Assert.Equal("New Q", diary.SelectedRow?.Title);
        Assert.Equal("Today", diary.SelectedRow?.DayHeading);
        Assert.Contains(nameof(DiaryViewModel.SelectedRow), announced);
    }

    [Fact]
    public async Task OfferTagsOnlyOnceAnEntryIsSelected()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", Now)]));
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        diary.SelectedEntry = null;
        Assert.False(diary.CanTagEntry);
        announced.Clear();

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

    [Fact]
    public async Task NotCloseToMoveTheAppWhileAnEntryIsUnsaved()
    {
        var place = new FakeProgramPlace();
        var diary = await ADiary(new InMemoryEntryStore([]), programPlace: place);
        diary.StartNewEntry();
        diary.Writing!.Body = "Half an answer";
        diary.Writing.Cancel();

        await diary.ProgramPlace!.AcceptAsync();
        Assert.Null(place.MovedTo);
        Assert.Contains("isn't saved yet", diary.ProgramPlace.Problem);

        diary.StartNewEntry();
        await diary.Writing!.SaveAsync();
        await diary.ProgramPlace.AcceptAsync();
        Assert.Equal(place.UsualFolder, place.MovedTo);
    }

    [Fact]
    public async Task NotCloseToMoveTheAppWhileALogPostIsUnsaved()
    {
        var place = new FakeProgramPlace();
        var diary = await ADiary(new InMemoryEntryStore([]), programPlace: place);
        diary.DailyLog.Write();
        diary.DailyLog.Writing!.Body = "Half a day";
        diary.DailyLog.Writing.Cancel();

        await diary.ProgramPlace!.AcceptAsync();

        Assert.Null(place.MovedTo);
    }

    // What is written after the last save would be lost.
    [Fact]
    public async Task TakeNothingMoreWhileTheAppMoves()
    {
        var place = new FakeProgramPlace();
        var diary = await ADiary(new InMemoryEntryStore([]), programPlace: place);
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await diary.ProgramPlace!.AcceptAsync();

        Assert.False(diary.IsBrowsing);
        Assert.Contains(nameof(DiaryViewModel.IsBrowsing), announced);
    }

    [Fact]
    public async Task AskOneQuestionAtATimeAboutTheApp()
    {
        var diary = await ADiary(
            new InMemoryEntryStore([]), programPlace: new FakeProgramPlace(), appMenu: new FakeAppMenu());

        Assert.True(diary.ProgramPlace!.IsAsked);
        Assert.Null(diary.AppMenu!.Message);
    }

    [Fact]
    public async Task WaitWithEverythingElseUntilItIsSaidWhereTheAppGoes()
    {
        var diary = await ADiary(new InMemoryEntryStore([]), programPlace: new FakeProgramPlace());
        Assert.False(diary.IsBrowsing);

        await diary.ProgramPlace!.DeclineAsync();

        Assert.True(diary.IsBrowsing);
        Assert.Equal("Let's get started", diary.WelcomeHeading);
    }

    [Fact]
    public async Task WelcomeSomeoneNewWithoutAVersionNumber()
    {
        var newDiary = await ADiary(new InMemoryEntryStore([]), programPlace: new FakeProgramPlace());
        var oldDiary = await ADiary(new InMemoryEntryStore([AnEntry("Why?", Now)]), programPlace: new FakeProgramPlace());

        Assert.Equal("Welcome to Inse", newDiary.ProgramPlace!.Heading);
        Assert.Equal("Welcome to Inse 1.1.0", oldDiary.ProgramPlace!.Heading);
    }

    private static Entry AnEntry(string title, DateTimeOffset createdAt) =>
        Entry.Create(title, "Body", DateOnly.FromDateTime(createdAt.DateTime), createdAt);

    private static async Task Add(DiaryViewModel diary, string title)
    {
        diary.StartNewEntry();
        diary.Writing!.Title = title;
        await diary.Writing.SaveAsync();
    }

    private static IEnumerable<string?> HeadingsOf(DiaryViewModel diary) =>
        diary.Rows.Select(row => row.DayHeading);

    private static Task<DiaryViewModel> ADiary(
        InMemoryEntryStore store, FakeDiaryKeeper? keeper = null, ManualTimeProvider? clock = null,
        FakeQuickCapture? quickCapture = null, FakeFilePicker? files = null,
        FakeProgramPlace? programPlace = null, FakeAppMenu? appMenu = null) =>
        DiaryViewModel.LoadAsync(
            store, clock ?? new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), keeper ?? new FakeDiaryKeeper(), files ?? new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(),
            quickCapture ?? new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper(),
            appMenu: appMenu, programPlace: programPlace);

    private static Task<DiaryViewModel> AnEmptyDiary(FakeQuickCapture? quickCapture = null) =>
        ADiary(new InMemoryEntryStore([]), quickCapture: quickCapture);
}
