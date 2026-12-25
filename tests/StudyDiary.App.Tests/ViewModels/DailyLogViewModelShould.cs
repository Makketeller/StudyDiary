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

public class DailyLogViewModelShould
{
    // 23:50 at +01:00, so that a few minutes are enough to reach another day.
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 23, 50, 0, TimeSpan.FromHours(1));
    private static readonly DateOnly Today = new(2026, 12, 22);

    private readonly ManualTimeProvider _clock = new(Now);

    private static DayLog APost(string body, int daysAgo = 0, int hour = 12)
    {
        var day = Today.AddDays(-daysAgo);
        return DayLog.Create(
            body, day, new DateTimeOffset(day, new TimeOnly(hour, 0), Now.Offset));
    }

    private static Entry AnEntry(string title, int daysAgo = 0, params string[] tags)
    {
        var entry = Entry.Create(title, "Body", Today.AddDays(-daysAgo), Now.AddDays(-daysAgo));
        entry.SetTags(tags.Select(tag => new Tag(tag)));
        return entry;
    }

    private Task<DiaryViewModel> ADiary(InMemoryEntryStore store) =>
        DiaryViewModel.LoadAsync(
            store, _clock, new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());

    private async Task<DiaryViewModel> ADiaryOnItsLog(params DayLog[] posts) =>
        await ADiaryOnItsLog(new InMemoryEntryStore([], posts));

    private async Task<DiaryViewModel> ADiaryOnItsLog(InMemoryEntryStore store)
    {
        var diary = await ADiary(store);
        diary.OpenDailyLog();
        return diary;
    }

    [Fact]
    public async Task ShowPostsFromElsewhereAndStayOnItsDay()
    {
        var diary = await ADiaryOnItsLog(DayLog.Create("Yesterday", Today.AddDays(-1), Now.AddDays(-1)));

        diary.DailyLog.Show([DayLog.Create("Today", Today, Now)]);

        Assert.Equal([Today, Today.AddDays(-1)], diary.DailyLog.Days.Select(row => row.Day));
        Assert.Equal(Today.AddDays(-1), diary.DailyLog.SelectedDay?.Day);
    }

    [Fact]
    public async Task ShowTheFirstPostFromElsewhere()
    {
        var diary = await ADiaryOnItsLog();

        diary.DailyLog.Show([DayLog.Create("Today", Today, Now)]);

        Assert.Equal(Today, diary.DailyLog.SelectedDay?.Day);
    }

    private static async Task Write(DiaryViewModel diary, string body)
    {
        diary.DailyLog.Write();
        diary.Writing!.Body = body;
        await diary.Writing.SaveAsync();
    }

    private static IEnumerable<string> BodiesOf(DiaryViewModel diary) =>
        diary.DailyLog.Posts.Select(post => post.Body);

    private static string TextOf(IEnumerable<TextPiece> pieces) => string.Concat(pieces.Select(piece => piece.Text));

    [Fact]
    public async Task KeepTheSymbolPanelAsItWasLeftInAnEntry()
    {
        var diary = await ADiaryOnItsLog();
        diary.StartNewEntry();
        diary.Writing!.Symbols.IsOpen = true;
        diary.Writing.Cancel();

        diary.DailyLog.Write();

        Assert.True(diary.Writing!.Symbols.IsOpen);
    }

    // The days

    [Fact]
    public async Task ListOnlyDaysWithPostsAndTheNewestFirst()
    {
        var diary = await ADiaryOnItsLog(
            APost("Old", daysAgo: 30), APost("New", daysAgo: 1), APost("Middle", daysAgo: 4));

        Assert.Equal(
            ["Monday 21", "Friday 18", "Sunday 22"], diary.DailyLog.Days.Select(day => day.Name));
        Assert.Equal(
            ["December 2026", null, "November 2026"],
            diary.DailyLog.Days.Select(day => day.MonthHeading));
    }

    [Fact]
    public async Task PreviewADayByTheFirstLineWrittenThen()
    {
        var diary = await ADiaryOnItsLog(
            APost("Later", hour: 17), APost("**Read** the paper.\n\nMore.", hour: 8));

        Assert.Equal("Read the paper.", TextOf(Assert.Single(diary.DailyLog.Days).Preview));
    }

    [Fact]
    public async Task PreviewAFormulaAsOne()
    {
        var diary = await ADiaryOnItsLog(APost("Got $T_c$ at last."));

        Assert.Equal(
            [new("Got "), new("$T_c$", Latex: "T_c"), new(" at last.")],
            Assert.Single(diary.DailyLog.Days).Preview);
    }

    [Fact]
    public async Task OpenOnTheNewestDay()
    {
        var diary = await ADiaryOnItsLog(APost("Old", daysAgo: 9), APost("New", daysAgo: 2));

        Assert.Equal("Sunday 20 December 2026", diary.DailyLog.Heading);
        Assert.Equal(["New"], BodiesOf(diary));
    }

    [Fact]
    public async Task ShowADaysPostsInTheOrderWritten()
    {
        var diary = await ADiaryOnItsLog(
            APost("Evening", hour: 17), APost("Morning", hour: 8), APost("Another day", daysAgo: 1));

        Assert.Equal(["Morning", "Evening"], BodiesOf(diary));
        Assert.Equal(["08:00", "17:00"], diary.DailyLog.Posts.Select(post => post.Time));
    }

    [Fact]
    public async Task ShowAnotherDayWhenItIsChosen()
    {
        var diary = await ADiaryOnItsLog(APost("New"), APost("Old", daysAgo: 3));

        diary.DailyLog.SelectedDay = diary.DailyLog.Days[1];

        Assert.Equal(["Old"], BodiesOf(diary));
    }

    [Fact]
    public async Task ShowNothingWhileTheLogIsEmpty()
    {
        var log = (await ADiaryOnItsLog()).DailyLog;

        Assert.False(log.HasPosts);
        Assert.Null(log.Heading);
        Assert.Empty(log.Posts);
        Assert.False(log.HasEntries);
    }

    // Writing

    [Fact]
    public async Task ShowANewPostUnderToday()
    {
        var store = new InMemoryEntryStore([], [APost("Old", daysAgo: 3)]);
        var diary = await ADiaryOnItsLog(store);

        await Write(diary, "First");
        _clock.Advance(TimeSpan.FromMinutes(5));
        await Write(diary, "Second");

        Assert.Null(diary.Writing);
        Assert.Equal("Tuesday 22 December 2026", diary.DailyLog.Heading);
        Assert.Equal(["First", "Second"], BodiesOf(diary));
        Assert.Equal(3, (await store.GetDayLogsAsync()).Count);
    }

    [Fact]
    public async Task KeepAPostOnTheDayItWasBegun()
    {
        var diary = await ADiaryOnItsLog();
        diary.DailyLog.Write();
        diary.Writing!.Body = "Written across midnight";
        _clock.Advance(TimeSpan.FromMinutes(15));

        await diary.Writing.SaveAsync();

        Assert.Equal("Tuesday 22 December 2026", diary.DailyLog.Heading);
        Assert.Equal("00:05", Assert.Single(diary.DailyLog.Posts).Time);
    }

    [Fact]
    public async Task WriteCancelledWordsOnTheDayTheyAreTakenUpAgain()
    {
        var diary = await ADiaryOnItsLog();
        diary.DailyLog.Write();
        diary.Writing!.Body = "Half a thought";
        diary.Writing.Cancel();
        _clock.Advance(TimeSpan.FromDays(1));

        diary.DailyLog.Write();

        Assert.Equal("Half a thought", diary.Writing!.Body);
        Assert.Equal("Wednesday 23 December 2026", diary.Writing.LogDay);
    }

    [Fact]
    public async Task StartWithAnEmptySheetAfterASave()
    {
        var diary = await ADiaryOnItsLog();
        await Write(diary, "First");

        diary.DailyLog.Write();

        Assert.Equal("", diary.Writing!.Body);
        Assert.False(diary.Writing.CanSave);
    }

    // Editing and deleting

    [Fact]
    public async Task ShowAndSaveAnEditWithoutMovingThePost()
    {
        var post = APost("Before", daysAgo: 3, hour: 8);
        var store = new InMemoryEntryStore([], [APost("New"), post]);
        var diary = await ADiaryOnItsLog(store);
        diary.DailyLog.SelectedDay = diary.DailyLog.Days[1];

        diary.DailyLog.Posts[0].Edit();
        Assert.Equal("Before", diary.Writing!.Body);
        diary.Writing.Body = "After";
        await diary.Writing.SaveAsync();

        Assert.Null(diary.Writing);
        Assert.Equal(["After"], BodiesOf(diary));
        Assert.Equal("After", TextOf(diary.DailyLog.Days[1].Preview));
        Assert.Equal(Now, post.ModifiedAt);
        Assert.Equal(["UpdateDayLogAsync"], store.Calls);
    }

    [Fact]
    public async Task WriteNothingWhenAnEditChangedNothing()
    {
        var post = APost("Before");
        var store = new InMemoryEntryStore([], [post]);
        var diary = await ADiaryOnItsLog(store);

        diary.DailyLog.Posts[0].Edit();
        await diary.Writing!.SaveAsync();

        Assert.Null(diary.Writing);
        Assert.Null(post.ModifiedAt);
        Assert.Empty(store.Calls);
    }

    [Fact]
    public async Task DeleteOnlyThePostTheQuestionWasAbout()
    {
        var store = new InMemoryEntryStore([], [APost("Morning", hour: 8), APost("Evening", hour: 17)]);
        var diary = await ADiaryOnItsLog(store);

        diary.DailyLog.Posts[0].AskToDelete();
        Assert.True(diary.DailyLog.IsConfirmingDelete);
        await diary.DailyLog.DeleteAsync();

        Assert.False(diary.DailyLog.IsConfirmingDelete);
        Assert.Equal(["Evening"], BodiesOf(diary));
        Assert.Equal("Evening", Assert.Single(await store.GetDayLogsAsync()).Body);
    }

    [Fact]
    public async Task DropTheQuestionWhenAnotherDayIsChosen()
    {
        var diary = await ADiaryOnItsLog(APost("New"), APost("Old", daysAgo: 3));
        diary.DailyLog.Posts[0].AskToDelete();

        diary.DailyLog.SelectedDay = diary.DailyLog.Days[1];

        Assert.False(diary.DailyLog.IsConfirmingDelete);
    }

    [Theory]
    [InlineData(1, "Oldest")]
    [InlineData(2, "Middle")]
    public async Task MoveToANeighbouringDayWhenADaysLastPostIsDeleted(int deleted, string shown)
    {
        var diary = await ADiaryOnItsLog(
            APost("Newest"), APost("Middle", daysAgo: 3), APost("Oldest", daysAgo: 5));
        diary.DailyLog.SelectedDay = diary.DailyLog.Days[deleted];

        diary.DailyLog.Posts[0].AskToDelete();
        await diary.DailyLog.DeleteAsync();

        Assert.Equal([shown], BodiesOf(diary));
        Assert.Equal(2, diary.DailyLog.Days.Length);
    }

    [Fact]
    public async Task BeEmptyAgainOnceTheLastPostIsDeleted()
    {
        var diary = await ADiaryOnItsLog(APost("Only"));

        diary.DailyLog.Posts[0].AskToDelete();
        await diary.DailyLog.DeleteAsync();

        Assert.False(diary.DailyLog.HasPosts);
        Assert.Null(diary.DailyLog.SelectedDay);
    }

    // Beside the diary

    [Fact]
    public async Task ListTheEntriesOfTheDay()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore(
            [AnEntry("That day", 0, "lab", "xrd"), AnEntry("Another day", daysAgo: 1)],
            [APost("Words")]));

        var entry = Assert.Single(diary.DailyLog.EntriesOfTheDay);

        Assert.Equal("That day", TextOf(entry.Headline));
        Assert.Equal("#lab #xrd", entry.Tags);
    }

    [Fact]
    public async Task OpenAnEntryOfTheDayInTheDiaryWhateverTheFilter()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("Tagged", 0, "lab"), AnEntry("Untagged", daysAgo: 1)],
            [APost("Words", daysAgo: 1)]));
        diary.ShowTag(new Tag("lab"));
        diary.OpenDailyLog();

        diary.DailyLog.EntriesOfTheDay[0].Open();

        Assert.False(diary.ShowsDailyLog);
        Assert.Equal("Untagged", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task GiveWayToTheEntriesWhenATagIsClicked()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Tagged", 0, "lab")]));

        diary.ShowTag(new Tag("lab"));

        Assert.False(diary.ShowsDailyLog);
    }

    [Fact]
    public async Task GiveWayToANewEntryOnceItIsSaved()
    {
        var diary = await ADiaryOnItsLog(APost("Words"));

        diary.StartNewEntry();
        diary.Writing!.Title = "New";
        await diary.Writing.SaveAsync();

        Assert.False(diary.ShowsDailyLog);
        Assert.Equal("New", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task PutAsideAQuestionAboutTheEntryItCovers()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Kept")]));
        diary.AskToDeleteEntry();

        diary.OpenDailyLog();

        Assert.False(diary.IsConfirmingDelete);
    }

    // In review

    private async Task<SessionViewModel> AReview(params DayLog[] posts)
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Asked", daysAgo: 2)], posts));
        diary.StartReview();
        return diary.Session!;
    }

    [Fact]
    public async Task BeOfferedInReviewOnlyWithTheAnswer()
    {
        var review = await AReview(APost("Words", daysAgo: 2));
        review.ToggleLog();

        Assert.False(review.HasLog);
        Assert.Empty(review.ShownLog);

        review.Reveal();
        Assert.True(review.HasLog);
        Assert.False(review.IsLogOpen);
    }

    [Fact]
    public async Task ShowInReviewEveryPostOfTheEntrysOwnDay()
    {
        var review = await AReview(
            APost("Evening", daysAgo: 2, hour: 17), APost("Morning", daysAgo: 2, hour: 8),
            APost("Today"));
        review.Reveal();

        review.ToggleLog();
        Assert.Equal(["Morning", "Evening"], review.ShownLog.Select(post => post.Body));
        Assert.Equal(["08:00", "17:00"], review.ShownLog.Select(post => post.Time));

        review.ToggleLog();
        Assert.Empty(review.ShownLog);
    }

    [Fact]
    public async Task OfferNothingInReviewForADayWithNothingWritten()
    {
        var review = await AReview(APost("Today"));

        review.Reveal();

        Assert.False(review.HasLog);
        Assert.False(review.CanToggleLog);
    }

    [Fact]
    public async Task BeClosedAgainForAnEntryThatAnUndoBringsBack()
    {
        var diary = await ADiary(new InMemoryEntryStore(
            [AnEntry("One", daysAgo: 2), AnEntry("Two", daysAgo: 2)], [APost("Words", daysAgo: 2)]));
        diary.StartReview();
        var review = diary.Session!;
        review.Reveal();
        await review.AnswerAsync(ReviewOutcome.Pass);
        review.Reveal();
        review.ToggleLog();

        await review.UndoAsync();

        Assert.True(review.HasLog);
        Assert.False(review.IsLogOpen);
    }

    [Fact]
    public async Task BeOfferedInFreePracticeToo()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Asked")], [APost("Words")]));
        diary.AskHowToPractise();
        diary.PracticeStart!.Selected = diary.PracticeStart.Choices[0];
        diary.PracticeStart.Start();

        diary.Session!.Reveal();

        Assert.True(diary.Session.HasLog);
    }
}
