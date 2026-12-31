// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>An old day, from the button to what a click opens (DESIGN §5).</summary>
public class LookBackViewModelShould : PaperTests
{
    // Now is 22 December 2026, so these are around the same date in 2025.
    private const int AYear = 365;

    private static DayLog APost(string body, int daysAgo, int hour = 0)
    {
        var at = Now.AddDays(-daysAgo).AddHours(hour);
        return DayLog.Create(body, DateOnly.FromDateTime(at.DateTime), at);
    }

    private static Entry AKnownEntry(string title, int daysAgo = 100, int box = 4)
    {
        var entry = AnEntry(title, daysAgo: daysAgo);
        entry.ApplyReview(new ReviewState(box, entry.CreatedOn));
        return entry;
    }

    private async Task<DiaryViewModel> LookBackAt(IEnumerable<Entry> entries, params DayLog[] log)
    {
        var diary = await ADiary(new InMemoryEntryStore(entries, log));
        diary.OpenLookBack();
        return diary;
    }

    private static IEnumerable<string> Headlines(IEnumerable<UnfoldingEntryRow> rows) =>
        rows.Select(row => TextOf(row.Headline));

    // The day

    [Fact]
    public async Task ShowEverythingFromThatDayInTheOrderItWasWritten()
    {
        var tagged = AnEntry("Bragg", daysAgo: AYear);
        tagged.SetTags([new Tag("lab"), new Tag("xrd")]);
        var diary = await LookBackAt(
            [tagged, AnEntry("Other day", daysAgo: 200)],
            APost("Evening", AYear, hour: 6), APost("Morning", AYear));
        var page = diary.LookBack;

        Assert.True(diary.ShowsLookBack);
        Assert.False(diary.ShowsEntries);
        Assert.Equal(("A year ago today", "Monday 22 December 2025"), (page.Heading, page.Date));
        Assert.Equal(["12:00 Morning", "18:00 Evening"], page.Posts.Select(post => $"{post.Time} {post.Body}"));
        var row = Assert.Single(page.EntriesOfTheDay);
        Assert.Equal(("Bragg", "#lab #xrd"), (TextOf(row.Headline), row.Note));
    }

    [Fact]
    public async Task ShowADayWithOnlyAPostOrOnlyAnEntry()
    {
        var page = (await LookBackAt([], APost("Alone", AYear))).LookBack;
        Assert.True(page is { HasDay: true, HasPosts: true, HasEntries: false });

        page = (await LookBackAt([AnEntry("Alone", daysAgo: 30)])).LookBack;
        Assert.True(page is { HasDay: true, HasPosts: false, HasEntries: true });
    }

    [Fact]
    public async Task HaveNoDayInAYoungDiary()
    {
        var page = (await LookBackAt([AnEntry("New", daysAgo: 2)])).LookBack;

        Assert.False(page.HasDay);
        Assert.Null(page.Heading);
        Assert.False(page.CanShowAnother);
        Assert.Empty(ShownDays.All);
    }

    // Something new each time

    private static void ComeBackLater(DiaryViewModel diary)
    {
        diary.ShowWholeDiary();
        diary.OpenLookBack();
    }

    [Fact]
    public async Task ShowAnotherDayTheNextTimeSomeoneComes()
    {
        var diary = await LookBackAt(
            [AnEntry("Full", daysAgo: AYear), AnEntry("Full too", daysAgo: AYear), AnEntry("Later", daysAgo: AYear - 2)]);
        Assert.Equal("Monday 22 December 2025", diary.LookBack.Date);

        diary.OpenLookBack();
        Assert.Equal("Monday 22 December 2025", diary.LookBack.Date);

        ComeBackLater(diary);
        Assert.Equal("Wednesday 24 December 2025", diary.LookBack.Date);
    }

    [Fact]
    public async Task RememberTheDaysShownAfterTheAppCloses()
    {
        Entry[] entries = [AnEntry("Full", daysAgo: AYear), AnEntry("Later", daysAgo: AYear - 2)];
        await LookBackAt(entries);

        var page = (await LookBackAt(entries)).LookBack;

        Assert.Equal("Wednesday 24 December 2025", page.Date);
        Assert.Equal(2, ShownDays.All.Count);
    }

    [Fact]
    public async Task ForgetADayShownLongAgo()
    {
        var today = DateOnly.FromDateTime(Now.DateTime);
        ShownDays.All = new Dictionary<DateOnly, DateOnly>
        {
            [today.AddYears(-2)] = today.AddMonths(-7),
            [today.AddYears(-3)] = today.AddMonths(-5),
        };

        await LookBackAt([AnEntry("One", daysAgo: AYear)]);

        Assert.Equal([today.AddYears(-3), today.AddYears(-1)], ShownDays.All.Keys.Order());
    }

    [Fact]
    public async Task ShowAnotherDayWhenAsked()
    {
        var page = (await LookBackAt([AnEntry("One", daysAgo: AYear), AnEntry("Two", daysAgo: 100)])).LookBack;
        Assert.True(page.CanShowAnother);

        page.ShowAnother();

        Assert.Equal(["Two"], Headlines(page.EntriesOfTheDay));
    }

    // From day to day

    [Fact]
    public async Task LeadToTheDaysBesideIt()
    {
        var page = (await LookBackAt(
            [AnEntry("Untitled below", daysAgo: AYear), AnEntry("", body: "Words of **its** own\nMore", daysAgo: AYear - 14)],
            APost("Two peaks", AYear), APost("On a Saturday\n\nMore", AYear + 2))).LookBack;

        Assert.Equal(("Two days earlier", "On a Saturday"), (page.Earlier?.Name, TextOf(page.Earlier!.Preview)));
        Assert.Equal(("Two weeks later", "Words of its own"), (page.Later?.Name, TextOf(page.Later!.Preview)));

        page.ShowLater();
        Assert.Equal("Monday 5 January 2026", page.Date);
        Assert.Null(page.Later);

        page.ShowEarlier();
        page.ShowEarlier();
        Assert.Equal("Saturday 20 December 2025", page.Date);
        Assert.Null(page.Earlier);
        Assert.Equal(3, ShownDays.All.Count);
    }

    // The lane

    private static IEnumerable<string> Labels(LookBackViewModel page) => page.Stones.Select(stone => stone.Label);

    [Fact]
    public async Task LayAStoneForEachDayAroundIt()
    {
        var page = (await LookBackAt(
            [AnEntry("Day", daysAgo: AYear), AnEntry("Too", daysAgo: AYear), AnEntry("Later", daysAgo: AYear - 14), AnEntry("New")],
            APost("On a *Saturday*\n\nMore", AYear + 2))).LookBack;

        Assert.Equal(["20 December", "22 December", "5 January 2026"], Labels(page));
        Assert.Equal([-1, 0, 1], page.Stones.Select(stone => stone.StepsAway));
        Assert.Equal([0, 1, 2], page.Stones.Select(stone => stone.Place));
        Assert.Equal(["Two days earlier: On a Saturday", "", "Two weeks later: Later"], page.Stones.Select(stone => stone.Way));
    }

    [Fact]
    public async Task GoToTheDayOfAStone()
    {
        var page = (await LookBackAt([AnEntry("Day", daysAgo: AYear), .. Enumerable.Range(1, 30).Select(i => AnEntry($"#{i}", daysAgo: AYear - 10 * i))])).LookBack;
        Assert.False(page.WasGoneTo);
        Assert.Equal(9, page.Stones.Length);

        page.GoTo(page.Stones[^1].Day);

        Assert.True(page.WasGoneTo);
        Assert.Equal(["#8"], Headlines(page.EntriesOfTheDay));
        Assert.Equal(Enumerable.Range(0, 17), page.Stones.Select(stone => stone.Place));
        Assert.Equal(8, page.Stones.Single(stone => stone.IsHere).Place);
    }

    [Fact]
    public async Task StandOnItsDayAlreadyWhenSomeoneComes()
    {
        var diary = await LookBackAt([AnEntry("One", daysAgo: AYear), AnEntry("Two", daysAgo: 100)]);
        diary.LookBack.ShowAnother();
        Assert.True(diary.LookBack.WasGoneTo);

        ComeBackLater(diary);

        Assert.False(diary.LookBack.WasGoneTo);
    }

    [Fact]
    public async Task HaveTheSkyOfTheComputersClock()
    {
        var page = (await LookBackAt([AnEntry("Day", daysAgo: AYear)])).LookBack;
        var announced = Announced(page);

        page.NoticeTheTime();

        Assert.Equal(SkyMoment.At(TimeOnly.FromDateTime(Now.DateTime)), page.Sky);
        Assert.Equal([nameof(page.Sky)], announced);
    }

    // The card

    [Fact]
    public async Task ShowTheLogFirstAndTheEntriesOnceAskedFor()
    {
        var page = (await LookBackAt([AnEntry("Day", daysAgo: AYear), AnEntry("Other", daysAgo: 100)], APost("Post", AYear))).LookBack;
        Assert.True(page is { ShowsLog: true, ListsEntries: false, CanSeeLearned: true, CanGoBackToTheDay: false });
        Assert.Equal("One thing you learned that day", page.LearnedText);

        page.SeeLearned();
        Assert.True(page is { ShowsLog: false, ListsEntries: true, CanSeeLearned: false, CanGoBackToTheDay: true });

        page.BackToTheDay();
        Assert.True(page.ShowsLog);

        page.SeeLearned();
        page.ShowAnother();
        Assert.Equal(LookBackCard.Day, page.Card);
    }

    [Fact]
    public async Task ListTheEntriesAtOnceOnADayWithoutALog()
    {
        var page = (await LookBackAt([AnEntry("Day", daysAgo: AYear), AnEntry("Too", daysAgo: AYear)])).LookBack;

        Assert.True(page is { ShowsLog: false, ListsEntries: true, CanSeeLearned: false, CanGoBackToTheDay: false });
        Assert.Equal("Two things you learned that day", page.LearnedText);
    }

    [Fact]
    public async Task GoBackToTheDayFromItsOwnStone()
    {
        var page = (await LookBackAt([AnEntry("Day", daysAgo: AYear), AKnownEntry("Known")])).LookBack;
        page.SeeStillWithYou();
        var announced = Announced(page);

        page.GoTo(page.Stones.Single(stone => stone.IsHere).Day);

        Assert.Equal(LookBackCard.Day, page.Card);
        // Or the view would have Puff go there again.
        Assert.DoesNotContain(nameof(page.Date), announced);
    }

    // An entry

    [Fact]
    public async Task UnfoldAnEntryAndOpenItInTheDiary()
    {
        var entry = AnEntry("Bragg", daysAgo: AYear);
        var diary = await LookBackAt([AnEntry("New"), entry]);
        var row = diary.LookBack.EntriesOfTheDay[0];
        Assert.True(row is { IsOpen: false, RepeatsTitle: false, HasBody: true });

        row.Toggle();
        Assert.True(row.IsOpen);

        row.OpenInDiary();
        Assert.True(diary.ShowsEntries);
        Assert.Same(entry, diary.SelectedEntry);
    }

    [Theory]
    [InlineData("What is ![this](a3f2c9d1b07e.png)?", true)]
    [InlineData("Why is **this** so?", true)]
    [InlineData("What is $S(q)$?", false)]
    public async Task RepeatATitleTheLineCannotShow(string title, bool expected)
    {
        var page = (await LookBackAt([AnEntry(title, daysAgo: AYear)])).LookBack;

        Assert.Equal(expected, page.EntriesOfTheDay[0].RepeatsTitle);
    }

    // While it is read

    [Fact]
    public async Task StayAsItIsReadWhenAnotherEntryComes()
    {
        var diary = await LookBackAt([AnEntry("Day", daysAgo: AYear), AKnownEntry("Known")], APost("Post", AYear), APost("Next", AYear - 1));
        var page = diary.LookBack;
        page.EntriesOfTheDay[0].Toggle();
        page.StillWithYou[0].Toggle();
        page.SeeLearned();
        var announced = Announced(page);

        diary.Entries.Insert(0, AnEntry("New"));

        Assert.True(page.EntriesOfTheDay[0].IsOpen);
        Assert.True(page.StillWithYou[0].IsOpen);
        // The view goes to the top of the page with every date it hears of, and
        // draws anew whatever else it does.
        Assert.DoesNotContain(nameof(page.Date), announced);
        Assert.DoesNotContain(nameof(page.Posts), announced);
        Assert.DoesNotContain(nameof(page.EntriesOfTheDay), announced);
        Assert.DoesNotContain(nameof(page.StillWithYou), announced);
        Assert.DoesNotContain(nameof(page.Later), announced);
        Assert.DoesNotContain(nameof(page.Stones), announced);
        Assert.DoesNotContain(nameof(page.Card), announced);
        Assert.Contains(nameof(page.SinceText), announced);
    }

    [Fact]
    public async Task ShowAnEntryThatChangedAndKeepItUnfolded()
    {
        var entry = AnEntry("Day", daysAgo: AYear);
        var diary = await LookBackAt([AnEntry("Day too", daysAgo: AYear), entry]);
        var before = diary.LookBack.EntriesOfTheDay;
        before[1].Toggle();

        entry.SetTags([new Tag("lab")]);
        diary.LookBack.NoticeChangedEntries();

        var after = diary.LookBack.EntriesOfTheDay;
        Assert.Same(before[0], after[0]);
        Assert.Equal(("#lab", true), (after[1].Note, after[1].IsOpen));
    }

    [Fact]
    public async Task StayAsItIsReadOverAReview()
    {
        var diary = await LookBackAt([AnEntry("Day", daysAgo: AYear), AnEntry("Day too", daysAgo: AYear)]);
        var page = diary.LookBack;
        page.EntriesOfTheDay[1].Toggle();
        var announced = Announced(page);

        diary.StartReview();
        ((ReviewViewModel)diary.Session!).Finish();

        Assert.Equal([false, true], page.EntriesOfTheDay.Select(row => row.IsOpen));
        Assert.DoesNotContain(nameof(page.Date), announced);
    }

    // Coming back from an entry

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StayAsItWasLeftWhenSomeoneComesBackFromAnEntry(bool withItsButton)
    {
        var diary = await LookBackAt(
            [
                AnEntry("Day", daysAgo: AYear), AnEntry("Other day", daysAgo: AYear - 2),
                .. Enumerable.Range(0, 20).Select(i => AKnownEntry($"#{i}", daysAgo: 100 + i)),
            ]);
        var page = diary.LookBack;
        page.EntriesOfTheDay[0].Toggle();
        var before = (page.Date, page.EntriesOfTheDay, page.StillWithYou);
        var announced = Announced(page);
        page.EntriesOfTheDay[0].OpenInDiary();

        if (withItsButton)
            diary.GoBackToLookBack();
        else
            diary.OpenLookBack();

        Assert.True(diary.ShowsLookBack);
        Assert.Equal(before, (page.Date, page.EntriesOfTheDay, page.StillWithYou));
        Assert.True(page.EntriesOfTheDay[0].IsOpen);
        // The view would go to the top of the page, or draw it anew.
        Assert.DoesNotContain(nameof(page.Date), announced);
        Assert.DoesNotContain(nameof(page.Posts), announced);
        Assert.DoesNotContain(nameof(page.EntriesOfTheDay), announced);
    }

    [Fact]
    public async Task OfferTheWayBackOnlyOnTheEntryOpenedFromIt()
    {
        var other = AnEntry("Other", daysAgo: AYear - 2);
        var diary = await LookBackAt([AnEntry("Day", daysAgo: AYear), other]);
        void OpenTheEntry() => diary.LookBack.EntriesOfTheDay[0].OpenInDiary();
        Assert.False(diary.CanGoBackToLookBack);

        OpenTheEntry();
        Assert.True(diary.CanGoBackToLookBack);

        diary.SelectedEntry = other;
        Assert.False(diary.CanGoBackToLookBack);

        diary.OpenLookBack();
        OpenTheEntry();
        diary.OpenDailyLog();
        diary.ShowWholeDiary();
        Assert.False(diary.CanGoBackToLookBack);
    }

    [Fact]
    public async Task KeepTheWayBackWhenTheEntryIsEdited()
    {
        var diary = await LookBackAt([AnEntry("Day", daysAgo: AYear), AnEntry("Other day", daysAgo: AYear - 2)]);
        diary.LookBack.EntriesOfTheDay[0].OpenInDiary();
        diary.StartEdit();
        diary.Writing!.Title = "Changed";
        await diary.Writing.SaveAsync();
        Assert.True(diary.CanGoBackToLookBack);

        diary.GoBackToLookBack();

        Assert.Equal(["Changed"], Headlines(diary.LookBack.EntriesOfTheDay));
    }

    [Fact]
    public async Task ShowAnotherDayOnceNothingIsLeftOfTheFirst()
    {
        // The entry on the page is another day's, so there is a way back.
        var known = AKnownEntry("Known", daysAgo: 200);
        var day = AnEntry("Day", daysAgo: AYear);
        var diary = await LookBackAt([known, day]);
        diary.LookBack.StillWithYou[0].OpenInDiary();
        diary.Entries.Remove(day);

        diary.GoBackToLookBack();

        Assert.Equal(["Known"], Headlines(diary.LookBack.EntriesOfTheDay));
    }

    [Fact]
    public async Task FoldEverythingForTheNextVisit()
    {
        var diary = await LookBackAt([AnEntry("Day", daysAgo: AYear), AKnownEntry("Known")]);
        diary.LookBack.EntriesOfTheDay[0].Toggle();
        diary.LookBack.StillWithYou[0].Toggle();

        for (var i = 0; i < 2; i++)
        {
            ComeBackLater(diary);
            Assert.DoesNotContain(
                diary.LookBack.EntriesOfTheDay.Concat(diary.LookBack.StillWithYou), row => row.IsOpen);
        }
    }

    private static List<string?> Announced(LookBackViewModel page)
    {
        var names = new List<string?>();
        page.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    // Still with you

    [Fact]
    public async Task ListOnlyWhatWasPassedAfterAMonth()
    {
        var page = (await LookBackAt(
            [
                AnEntry("Day", daysAgo: AYear), AKnownEntry("Known"),
                AKnownEntry("Older", daysAgo: 300, box: 5), AKnownEntry("Not yet", box: 3),
            ]))
            .LookBack;

        Assert.Equal(["Older", "Known"], Headlines(page.StillWithYou));
        Assert.Equal("25 February 2026", page.StillWithYou[0].Note);
    }

    [Fact]
    public async Task ListAFewAndNotAlwaysTheSame()
    {
        var diary = await LookBackAt(Enumerable.Range(0, 20).Select(i => AKnownEntry($"#{i}", daysAgo: 100 + i)));
        var lists = new HashSet<string>();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(3, diary.LookBack.StillWithYou.Length);
            lists.Add(string.Join(' ', Headlines(diary.LookBack.StillWithYou)));
            ComeBackLater(diary);
        }

        Assert.True(lists.Count > 1);
    }

    [Fact]
    public async Task NotListWhatIsOnThePageAlready()
    {
        var page = (await LookBackAt([AKnownEntry("Known", daysAgo: AYear)])).LookBack;

        Assert.Equal(["Known"], Headlines(page.EntriesOfTheDay));
        Assert.False(page.HasStillWithYou);
    }

    [Fact]
    public async Task ShowOneOfThemAfterTheOther()
    {
        var page = (await LookBackAt(
            [AnEntry("Day", daysAgo: AYear), AKnownEntry("Known"), AKnownEntry("Older", daysAgo: 300)])).LookBack;

        page.SeeStillWithYou();
        Assert.True(page is { ShowsStillWithYou: true, ShowsLog: false, ListsEntries: false, HasOthersRemembered: true });
        Assert.Equal("Older", page.Remembered!.Title);
        Assert.Equal("You wrote this in February 2026, and knew it the last time it came back.", page.RememberedText);

        page.RememberAnother();
        Assert.Equal("Known", page.Remembered!.Title);

        page.RememberAnother();
        Assert.Equal("Older", page.Remembered!.Title);
    }

    [Fact]
    public async Task KeepTheOneOnTheCardWhenSomeoneComesBackFromIt()
    {
        var diary = await LookBackAt(
            [AnEntry("Day", daysAgo: AYear), AKnownEntry("Known"), AKnownEntry("Older", daysAgo: 300)]);
        diary.LookBack.SeeStillWithYou();
        diary.LookBack.RememberAnother();
        diary.LookBack.Remembered!.OpenInDiary();

        diary.GoBackToLookBack();

        Assert.True(diary.LookBack.ShowsStillWithYou);
        Assert.Equal("Known", diary.LookBack.Remembered!.Title);
    }

    [Fact]
    public async Task ShowTheDayOnceNoneOfThemIsLeft()
    {
        var known = AKnownEntry("Known");
        var diary = await LookBackAt([AnEntry("Day", daysAgo: AYear), known]);
        diary.LookBack.SeeStillWithYou();

        diary.Entries.Remove(known);

        Assert.Equal((LookBackCard.Day, null, ""), (diary.LookBack.Card, diary.LookBack.Remembered, diary.LookBack.RememberedText));
    }

    [Fact]
    public async Task LetGoOfAnEntryFailedInAReviewStartedFromThePage()
    {
        // In box 4 for more than six months, so it is ready.
        var diary = await LookBackAt([AKnownEntry("Known", daysAgo: 300), AnEntry("Day", daysAgo: AYear)]);
        Assert.Equal(["Known"], Headlines(diary.LookBack.StillWithYou));

        diary.StartReview();
        var review = (ReviewViewModel)diary.Session!;
        while (review.CurrentEntry is { } current)
        {
            review.Reveal();
            await review.AnswerAsync(current.Title == "Known" ? ReviewOutcome.Fail : ReviewOutcome.Pass);
        }

        review.Finish();

        Assert.True(diary.ShowsLookBack);
        Assert.False(diary.LookBack.HasStillWithYou);
        Assert.Equal("Kept since 22 December 2025: 2 entries and 2 reviews.", diary.LookBack.SinceText);
    }

    // The whole diary

    [Fact]
    public async Task CountOnlyWhatGrows()
    {
        Assert.Equal(
            "Kept since 1 February 2026.", (await LookBackAt([], APost("Post", daysAgo: 324))).LookBack.SinceText);
        Assert.Equal(
            "Kept since 1 February 2026: 1 entry.",
            (await LookBackAt([AnEntry("One", daysAgo: 324)])).LookBack.SinceText);
        Assert.Equal(
            "Kept since 1 February 2026: 1,200 entries.",
            (await LookBackAt(Enumerable.Range(0, 1200).Select(_ => AnEntry("One", daysAgo: 324)))).LookBack.SinceText);
    }
}
