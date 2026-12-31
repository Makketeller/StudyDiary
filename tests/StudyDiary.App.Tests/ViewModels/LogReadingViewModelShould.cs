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

public class LogReadingViewModelShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.FromHours(1));
    private static readonly DateOnly Today = new(2026, 12, 22);

    private static DayLog APost(string body, int daysAgo, int hour = 12)
    {
        var day = Today.AddDays(-daysAgo);
        return DayLog.Create(body, day, new DateTimeOffset(day, new TimeOnly(hour, 0), Now.Offset));
    }

    private static Entry AnEntry(string title, int daysAgo) =>
        Entry.Create(title, "Body", Today.AddDays(-daysAgo), Now.AddDays(-daysAgo));

    // One post on each of so many days, the oldest called "1".
    private static DayLog[] PostsOnDays(int count) =>
        [.. Enumerable.Range(1, count).Select(number => APost($"{number}", daysAgo: 3 * (count - number)))];

    private static async Task<DiaryViewModel> ADiaryOnItsLog(InMemoryEntryStore store)
    {
        var diary = await DiaryViewModel.LoadAsync(
            store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());
        diary.OpenDailyLog();
        return diary;
    }

    private static async Task<DailyLogViewModel> ALogReadFrom(int daysAgo, params DayLog[] posts)
    {
        var log = (await ADiaryOnItsLog(new InMemoryEntryStore([], posts))).DailyLog;
        ReadFrom(log, daysAgo);
        return log;
    }

    private static void ReadFrom(DailyLogViewModel log, int daysAgo)
    {
        log.Show(Today.AddDays(-daysAgo));
        log.Read();
    }

    private static IEnumerable<string> BodiesIn(DailyLogViewModel log) =>
        log.Reading!.Days.SelectMany(day => day.Posts).Select(post => post.Body);

    // The pages

    [Fact]
    public async Task HoldTheWholeLogAndOpenAtTheChosenDay()
    {
        var log = await ALogReadFrom(
            daysAgo: 40, APost("Newest", 0), APost("Before", 90), APost("Next", 12), APost("Chosen", 40));
        var reading = log.Reading!;

        Assert.Equal(["Before", "Chosen", "Next", "Newest"], BodiesIn(log));
        Assert.Equal("Thursday 12", reading.Days[reading.Place].Heading);
        Assert.Equal([false, true, false, false], reading.Days.Select(day => day.HasBookmark));
    }

    [Fact]
    public async Task BeInMonthsWithTheOldestFirst()
    {
        var log = await ALogReadFrom(daysAgo: 0, APost("Newest", 0), APost("Same month", 12), APost("Oldest", 40));

        Assert.Equal(["November 2026", "December 2026"], log.Reading!.Months.Select(month => month.Name));
        Assert.Equal([1, 2], log.Reading.Months.Select(month => month.Days.Length));
        Assert.Equal("November 2026", log.Reading.FirstMonth);
    }

    [Fact]
    public async Task ShowADaysPostsInTheOrderWritten()
    {
        var log = await ALogReadFrom(daysAgo: 2, APost("Evening", 2, hour: 17), APost("Morning", 2, hour: 8));

        var day = Assert.Single(log.Reading!.Days);

        Assert.Equal(["Morning", "Evening"], day.Posts.Select(post => post.Body));
        Assert.Equal(["08:00", "17:00"], day.Posts.Select(post => post.Time));
    }

    [Fact]
    public async Task OpenAtItsFirstPageWithoutABookmark()
    {
        var log = (await ADiaryOnItsLog(new InMemoryEntryStore([], PostsOnDays(30)))).DailyLog;
        log.ShowAllDays();

        log.ReadFromTheBeginning();

        Assert.Equal(0, log.Reading!.Place);
        Assert.DoesNotContain(log.Reading.Days, day => day.HasBookmark);
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(4, 4)]
    [InlineData(99, 29)]
    public async Task StayBetweenItsCovers(int asked, int place)
    {
        var log = await ALogReadFrom(daysAgo: 0, PostsOnDays(30));

        log.Reading!.Place = asked;

        Assert.Equal(place, log.Reading.Place);
    }

    [Fact]
    public async Task NotOfferToLeafThroughASingleDay()
    {
        var log = await ALogReadFrom(daysAgo: 0, APost("Only", 0));

        Assert.False(log.Reading!.HasMoreThanADay);
    }

    // The entries of a day

    [Fact]
    public async Task ShowTheEntriesUnderTheDayTheyWereWrittenOn()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore(
            [AnEntry("With it", 5), AnEntry("On a day without a post", 4)],
            [APost("Words", 5), APost("More words", 1)]));

        ReadFrom(diary.DailyLog, daysAgo: 5);
        var days = diary.DailyLog.Reading!.Days;

        Assert.Equal(2, days.Length);
        Assert.Equal("With it", Assert.Single(days[0].Entries).Title);
        Assert.False(days[1].HasEntries);
    }

    [Fact]
    public async Task ShowWhatWasLearnedOnASlip()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("One", 5), AnEntry("Two", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var reading = diary.DailyLog.Reading!;
        Assert.Equal("Two things learned", reading.Days[0].LearnedText);

        reading.ShowSlip(reading.Days[0]);
        Assert.Equal("What you learned on 17 December 2026", reading.Slip!.LearnedHeading);
        Assert.DoesNotContain(reading.Slip.Entries, entry => entry.IsOpen);

        reading.CloseSlip();
        Assert.Null(reading.Slip);
    }

    [Fact]
    public async Task ShowASingleEntryAtOnce()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("One", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var reading = diary.DailyLog.Reading!;

        reading.ShowSlip(reading.Days[0]);

        Assert.True(Assert.Single(reading.Slip!.Entries).IsOpen);
    }

    [Fact]
    public async Task StayOpenWhileAnEntryIsLookedAtInTheDiary()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Asked", 5)], [APost("Words", 5), APost("First", 9)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var reading = diary.DailyLog.Reading!;

        reading.Days[1].Entries[0].OpenInDiary();
        Assert.True(diary.ShowsEntries);
        Assert.True(diary.ShowsMenu);
        Assert.Equal("Asked", diary.SelectedRow?.Title);

        diary.OpenDailyLog();
        Assert.Same(reading, diary.DailyLog.Reading);
        Assert.Equal(1, reading.Place);
        Assert.Null(reading.Slip);
        Assert.False(diary.ShowsMenu);
    }

    [Fact]
    public async Task FollowAnEntryThatIsEdited()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Before", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        diary.DailyLog.Reading!.Days[0].Entries[0].OpenInDiary();

        diary.StartEdit();
        diary.Writing!.Title = "After";
        await diary.Writing.SaveAsync();

        Assert.Equal("After", Assert.Single(diary.DailyLog.Reading!.Days[0].Entries).Title);
    }

    [Fact]
    public async Task DropAnEntryThatIsDeleted()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Gone", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        diary.DailyLog.Reading!.Days[0].Entries[0].OpenInDiary();

        diary.AskToDeleteEntry();
        await diary.DeleteEntryAsync();

        Assert.False(diary.DailyLog.Reading!.Days[0].HasEntries);
    }

    [Fact]
    public async Task TakeInACapturedPostAndStayAtItsDay()
    {
        var log = await ALogReadFrom(daysAgo: 3, APost("Older", 3), APost("Morning", 0, hour: 8));
        var reading = log.Reading!;

        log.Show([APost("Captured", 0, hour: 11), APost("Long ago", 80)]);

        Assert.Same(reading, log.Reading);
        Assert.Equal(["Long ago", "Older", "Morning", "Captured"], BodiesIn(log));
        Assert.Equal("Saturday 19", reading.Days[reading.Place].Heading);
        Assert.True(reading.Days[reading.Place].HasBookmark);
    }

    // Only reading

    [Fact]
    public async Task SaveNothingAndLeaveTheSameEntriesReady()
    {
        var entry = AnEntry("Asked", 5);
        var before = entry.ReviewState;
        var store = new InMemoryEntryStore([entry], [.. PostsOnDays(30), APost("Words", 5)]);
        var diary = await ADiaryOnItsLog(store);

        ReadFrom(diary.DailyLog, daysAgo: 5);
        diary.DailyLog.Reading!.ShowSlip(diary.DailyLog.Reading.Days[diary.DailyLog.Reading.Place]);
        diary.DailyLog.Reading.Place = 0;
        diary.DailyLog.Reading.Close();

        Assert.Empty(store.Calls);
        Assert.Empty(store.HistoryOf(entry.Id));
        Assert.Equal(before, entry.ReviewState);
    }

    [Fact]
    public async Task LeaveTheLogOfferedInReview()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Asked", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);

        diary.StartReview();
        diary.Session!.Reveal();
        diary.Session.ToggleLog();

        Assert.Equal("Words", Assert.Single(diary.Session.ShownLog).Body);
    }

    // Coming and going

    [Fact]
    public async Task NotBeginInAnEmptyLog()
    {
        var log = (await ADiaryOnItsLog(new InMemoryEntryStore([]))).DailyLog;

        log.Read();

        Assert.False(log.IsReading);
    }

    [Fact]
    public async Task GoBackToTheDayTheLogWasOn()
    {
        var log = await ALogReadFrom(daysAgo: 14, APost("Newest", 0), APost("Middle", 14));

        log.Reading!.Close();

        Assert.False(log.IsReading);
        Assert.Equal(["Middle"], log.Posts.Select(post => post.Body));
    }

    [Fact]
    public async Task OpenOneOfItsDaysOnTheLogsPage()
    {
        var log = await ALogReadFrom(daysAgo: 60, APost("Newest", 0), APost("Middle", 14), APost("Oldest", 60));

        log.Reading!.Days[1].Open();

        Assert.False(log.IsReading);
        Assert.Equal(["Middle"], log.Posts.Select(post => post.Body));
    }

    [Fact]
    public async Task GiveWayToADayTheSearchFound()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([], [APost("Newest", 0), APost("Neutrons", 14)]));
        ReadFrom(diary.DailyLog, daysAgo: 0);

        diary.DailyLog.Show(Today.AddDays(-14));

        Assert.False(diary.DailyLog.IsReading);
        Assert.Equal(["Neutrons"], diary.DailyLog.Posts.Select(post => post.Body));
    }

    [Fact]
    public async Task DropAQuestionAboutDeletingAPost()
    {
        var log = (await ADiaryOnItsLog(new InMemoryEntryStore([], [APost("Kept", 0)]))).DailyLog;
        log.Posts[0].AskToDelete();

        log.Read();

        Assert.False(log.IsConfirmingDelete);
    }
}
