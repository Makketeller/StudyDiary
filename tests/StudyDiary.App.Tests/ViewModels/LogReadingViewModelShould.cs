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
        log.SelectedDay = log.Days.Single(row => row.Day == Today.AddDays(-daysAgo));
        log.Read();
    }

    private static IEnumerable<string> BodiesIn(DailyLogViewModel log) =>
        log.Reading!.Days.SelectMany(day => day.Posts).Select(post => post.Body);

    private static string TextOf(IEnumerable<TextPiece> pieces) => string.Concat(pieces.Select(piece => piece.Text));

    // The text

    [Fact]
    public async Task RunFromTheChosenDayTowardsNow()
    {
        var log = await ALogReadFrom(
            daysAgo: 40, APost("Newest", 0), APost("Before", 90), APost("Next", 12), APost("Chosen", 40));

        Assert.Equal(["Chosen", "Next", "Newest"], BodiesIn(log));
        Assert.Equal("Thursday 12 November 2026", log.Reading!.Days[0].Heading);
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
    public async Task ReadOnThroughEveryDayOnceAndInOrder()
    {
        var log = await ALogReadFrom(daysAgo: 3 * 29, PostsOnDays(30));
        var reading = log.Reading!;
        Assert.InRange(reading.Days.Count, 2, 29);
        Assert.False(reading.IsAtTheEnd);

        for (var i = 0; i < 30; i++)
            reading.ReadOn();

        Assert.Equal(Enumerable.Range(1, 30).Select(number => $"{number}"), BodiesIn(log));
        Assert.True(reading.IsAtTheEnd);
    }

    // Where to begin

    [Fact]
    public async Task LeadToTheWrittenDayBeforeAndToTheFirst()
    {
        var log = await ALogReadFrom(
            daysAgo: 0, APost("Newest", 0), APost("**Middle** one", 14), APost("Oldest", 60));

        Assert.Equal("Two weeks earlier", log.Reading!.Earlier!.Name);
        Assert.Equal("Middle one", TextOf(log.Reading.Earlier.Preview));
        Assert.Equal("Oldest", TextOf(log.Reading.First!.Preview));
    }

    [Fact]
    public async Task LeadToTheFirstDayOnlyOnce()
    {
        var log = await ALogReadFrom(daysAgo: 0, APost("Newest", 0), APost("Oldest", 60));

        Assert.NotNull(log.Reading!.Earlier);
        Assert.Null(log.Reading.First);
    }

    [Fact]
    public async Task LeadNowhereEarlierFromTheFirstDay()
    {
        var log = await ALogReadFrom(daysAgo: 60, APost("Newest", 0), APost("Oldest", 60));

        Assert.Null(log.Reading!.Earlier);
        Assert.Null(log.Reading.First);
    }

    [Fact]
    public async Task BeginOneWrittenDayEarlier()
    {
        var log = await ALogReadFrom(
            daysAgo: 0, APost("Newest", 0), APost("Middle", 14), APost("Oldest", 60));

        log.Reading!.StartEarlier();

        Assert.Equal(["Middle", "Newest"], BodiesIn(log));
        Assert.Equal("Oldest", TextOf(log.Reading.Earlier!.Preview));
    }

    [Fact]
    public async Task BeginWhereTheLogDoes()
    {
        var log = await ALogReadFrom(daysAgo: 0, PostsOnDays(30));

        log.Reading!.StartFromTheFirst();

        Assert.Equal("1", BodiesIn(log).First());
        Assert.Null(log.Reading.Earlier);
        Assert.False(log.Reading.IsAtTheEnd);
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

        Assert.Equal(2, days.Count);
        Assert.Equal("With it", Assert.Single(days[0].Entries).Title);
        Assert.False(days[1].HasEntries);
    }

    [Fact]
    public async Task KeepItsPlaceWhileAnEntryIsLookedAtInTheDiary()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Asked", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var reading = diary.DailyLog.Reading!;
        reading.Days[0].Entries[0].Toggle();

        reading.Days[0].Entries[0].OpenInDiary();
        Assert.True(diary.ShowsEntries);
        Assert.Equal("Asked", diary.SelectedRow?.Title);

        diary.OpenDailyLog();
        Assert.Same(reading, diary.DailyLog.Reading);
        Assert.True(reading.Days[0].Entries[0].IsOpen);
    }

    [Fact]
    public async Task FollowAnEntryThatIsEditedAndLeaveItUnfolded()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Before", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var day = diary.DailyLog.Reading!.Days[0];
        day.Entries[0].Toggle();
        day.Entries[0].OpenInDiary();

        diary.StartEdit();
        diary.Writing!.Title = "After";
        await diary.Writing.SaveAsync();

        Assert.Equal("After", Assert.Single(day.Entries).Title);
        Assert.True(day.Entries[0].IsOpen);
    }

    [Fact]
    public async Task StayWhereItIsWhenAnEntryIsAdded()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Open", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var reading = diary.DailyLog.Reading!;
        var day = reading.Days[0];
        day.Entries[0].Toggle();
        var announced = new List<string?>();
        reading.PropertyChanged += (_, change) => announced.Add(change.PropertyName);

        diary.Entries.Insert(0, AnEntry("Added", 5));

        // The view goes to the top when the beginning is announced.
        Assert.Empty(announced);
        Assert.Same(day, Assert.Single(reading.Days));
        Assert.Equal([true, false], day.Entries.OrderByDescending(row => row.Title).Select(row => row.IsOpen));
    }

    // An image drawn again loses the reader's place.
    [Fact]
    public async Task ShowACapturedPostAndStayOpen()
    {
        var log = await ALogReadFrom(daysAgo: 3, APost("Older", 3), APost("Morning", 0, hour: 8));
        var reading = log.Reading;

        log.Show([APost("Captured", 0, hour: 11)]);

        Assert.Same(reading, log.Reading);
        Assert.Equal(["Older", "Morning", "Captured"], BodiesIn(log));
        Assert.True(log.Reading!.IsAtTheEnd);
    }

    [Fact]
    public async Task ReadOnToADayThatACapturedPostBegan()
    {
        var log = await ALogReadFrom(daysAgo: 3, APost("Older", 3));

        log.Show([APost("Captured", 0)]);
        Assert.False(log.Reading!.IsAtTheEnd);
        log.Reading.ReadOn();

        Assert.Equal(["Older", "Captured"], BodiesIn(log));
        Assert.True(log.Reading.IsAtTheEnd);
    }

    [Fact]
    public async Task KeepTheRowsOfEntriesThatDidNotChange()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore(
            [AnEntry("Kept", 5), AnEntry("Alone", 2)], [APost("Words", 5), APost("More words", 2)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var days = diary.DailyLog.Reading!.Days;
        var kept = days[0].Entries[0];
        var announced = new List<string?>();
        days[1].PropertyChanged += (_, change) => announced.Add(change.PropertyName);

        diary.Entries.Insert(0, AnEntry("Added", 5));

        Assert.Equal(2, days[0].Entries.Length);
        Assert.Contains(kept, days[0].Entries);
        Assert.Empty(announced);
    }

    [Fact]
    public async Task DropAnEntryThatIsDeleted()
    {
        var diary = await ADiaryOnItsLog(new InMemoryEntryStore([AnEntry("Gone", 5)], [APost("Words", 5)]));
        ReadFrom(diary.DailyLog, daysAgo: 5);
        var day = diary.DailyLog.Reading!.Days[0];
        day.Entries[0].OpenInDiary();

        diary.AskToDeleteEntry();
        await diary.DeleteEntryAsync();

        Assert.False(day.HasEntries);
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
        diary.DailyLog.Reading!.Days[0].Entries[0].Toggle();
        diary.DailyLog.Reading.StartFromTheFirst();
        diary.DailyLog.Reading.ReadOn();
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
