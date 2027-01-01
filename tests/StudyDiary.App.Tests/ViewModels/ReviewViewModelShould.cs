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

public class ReviewViewModelShould
{
    [Fact]
    public async Task ServeOnlyReadyEntries()
    {
        var review = await AReview(new InMemoryEntryStore(
            [AnEntry("Ready", daysAgo: 1), AnEntry("Written today", daysAgo: 0)]));

        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);

        Assert.Equal(new[] { "Ready" }, served.Select(entry => entry.Title));
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(6, 5)]
    public async Task ServeAsManyAsTheUserChose(int ready, int expected)
    {
        var size = new FakeSessionSize();
        await size.UseAsync(5);
        var diary = await ADiary(new InMemoryEntryStore(ReadyEntries(ready)), size);
        diary.StartReview();

        var served = await AnswerTheWholeSession((ReviewViewModel)diary.Session!, ReviewOutcome.Pass);

        Assert.Equal(expected, served.Count);
    }

    [Fact]
    public async Task KeepGoingWithAsManyAsTheUserChose()
    {
        var size = new FakeSessionSize();
        await size.UseAsync(20);
        var diary = await ADiary(new InMemoryEntryStore(ReadyEntries(30)), size);
        diary.StartReview();
        var review = (ReviewViewModel)diary.Session!;
        await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        review.KeepGoing();

        Assert.Equal(10, (await AnswerTheWholeSession(review, ReviewOutcome.Pass)).Count);
    }

    // Puff never says how it went (DESIGN §5).
    [Theory]
    [InlineData(ReviewOutcome.Pass)]
    [InlineData(ReviewOutcome.Fail)]
    public async Task EndWithTheSameBirdWhateverTheAnswersWere(ReviewOutcome outcome)
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(3)));
        // What the page has been told, which can be older than what is so.
        var onThePage = review.EndPose;
        review.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ReviewViewModel.EndPose))
                onThePage = review.EndPose;
        };

        await AnswerTheWholeSession(review, outcome);

        Assert.Equal(PuffPose.TakingOff, onThePage);
    }

    [Fact]
    public async Task LetTheBirdSleepWhenNothingIsReady() =>
        Assert.Equal(PuffPose.Asleep, (await AReview(new InMemoryEntryStore([]))).EndPose);

    [Theory]
    [InlineData(10, 10)]
    [InlineData(11, 10)]
    [InlineData(40, 10)]
    public async Task ServeAWholeSessionFromTheStart(int ready, int expected)
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(ready)));

        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);

        Assert.Equal(expected, served.Count);
        Assert.Equal(ready > expected, review.CanKeepGoing);
    }

    [Theory]
    [InlineData(5, new[] { DanceKind.None, DanceKind.Small, DanceKind.None, DanceKind.Big, DanceKind.None, DanceKind.Big })]
    [InlineData(10, new[] { DanceKind.Small, DanceKind.Big, DanceKind.Big, DanceKind.Big })]
    [InlineData(20, new[] { DanceKind.Big, DanceKind.Big })]
    [InlineData(30, new[] { DanceKind.Big, DanceKind.Big })]
    public async Task DanceForEveryTenAndMoreFromTwentyOn(int size, DanceKind[] expected)
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(100)), size);
        var danced = new List<DanceKind>();

        foreach (var _ in expected)
        {
            await AnswerTheWholeSession(review, ReviewOutcome.Pass);
            danced.Add(review.Dance);
            review.KeepGoing();
            Assert.Equal(DanceKind.None, review.Dance);
        }

        Assert.Equal(expected, danced);
    }

    // The twentieth can be the last one too: there is one dance, for the greater feat.
    [Theory]
    [InlineData(1, ReviewOutcome.Pass)]
    [InlineData(10, ReviewOutcome.Fail)]
    [InlineData(20, ReviewOutcome.Pass)]
    public async Task DanceTheFinaleOnceNothingIsReady(int ready, ReviewOutcome outcome)
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(ready)));
        do
        {
            review.KeepGoing();
            await AnswerTheWholeSession(review, outcome);
        }
        while (review.CanKeepGoing);

        Assert.Equal(DanceKind.Finale, review.Dance);
        Assert.Equal("That was everything", review.EndHeading);
    }

    [Fact]
    public async Task NotDanceWhenNothingWasReady()
    {
        var review = await AReview(new InMemoryEntryStore([]));

        Assert.Equal(DanceKind.None, review.Dance);
        Assert.Equal("Nothing is ready to review right now", review.EndHeading);
    }

    [Fact]
    public async Task CountAnUndoneAnswerOnce()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(30)));
        await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        await review.UndoAsync();
        Assert.Equal(DanceKind.None, review.Dance);
        await AnswerTheWholeSession(review, ReviewOutcome.Fail);
        Assert.Equal(DanceKind.Small, review.Dance);

        review.KeepGoing();
        await review.UndoAsync();
        await AnswerTheWholeSession(review, ReviewOutcome.Pass);

        Assert.Equal(DanceKind.Big, review.Dance);
    }

    [Fact]
    public async Task TellThePageToDanceOnceItIsKnownWhatFor()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(11)));
        var danced = new List<DanceKind>();
        review.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ReviewViewModel.Dance) && review.Dance != DanceKind.None)
                danced.Add(review.Dance);
        };

        await AnswerTheWholeSession(review, ReviewOutcome.Pass);

        Assert.Equal([DanceKind.Small], danced);
    }

    [Fact]
    public async Task ServeTheLongestReadyHalfOfALargePool()
    {
        var entries = ReadyEntries(17);
        var review = await AReview(new InMemoryEntryStore(entries));

        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);

        // Entry #i was written i + 1 days ago, so the last have waited longest.
        foreach (var entry in entries.TakeLast(5))
            Assert.Contains(entry, served);
    }

    [Fact]
    public async Task NotOfferToKeepGoingOnceNothingIsReady()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(3)));

        await AnswerTheWholeSession(review, ReviewOutcome.Fail);

        Assert.True(review.IsSessionOver);
        Assert.False(review.CanKeepGoing);
    }

    [Fact]
    public async Task ServeOnlyWhatTheListShowsWhenAskedTo()
    {
        var physics = AnEntry("Physics", daysAgo: 1);
        physics.SetTags([new Tag("physics")]);
        var diary = await ADiary(new InMemoryEntryStore([physics, AnEntry("German", daysAgo: 2)]));
        diary.ShowTag(new Tag("physics"));

        diary.StartFilteredReview();

        var review = Assert.IsType<ReviewViewModel>(diary.Session);
        Assert.Equal("Filter: #physics", review.About);
        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        Assert.Equal(new[] { "Physics" }, served.Select(entry => entry.Title));
        Assert.Equal("Nothing here is ready right now", review.EndHeading);
        // The German is still ready, so this was not everything.
        Assert.Equal(DanceKind.Small, review.Dance);
    }

    [Theory]
    [InlineData(19, DanceKind.Small)]
    [InlineData(22, DanceKind.Big)]
    public async Task DanceAtTheEndOfAFilterForAllThatWasReviewed(int ready, DanceKind expected)
    {
        var entries = ReadyEntries(ready);
        foreach (var entry in entries)
            entry.SetTags([new Tag("physics")]);
        var diary = await ADiary(new InMemoryEntryStore([.. entries, AnEntry("German", daysAgo: 2)]));
        diary.ShowTag(new Tag("physics"));
        diary.StartFilteredReview();
        var review = Assert.IsType<ReviewViewModel>(diary.Session);

        do
        {
            review.KeepGoing();
            await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        }
        while (review.CanKeepGoing);

        Assert.Equal(expected, review.Dance);
    }

    // A filter that stayed on would be a default nobody chose (DESIGN §4).
    [Fact]
    public async Task StartWithEverythingAgainAfterAFilteredSession()
    {
        var physics = AnEntry("Physics", daysAgo: 1);
        physics.SetTags([new Tag("physics")]);
        var diary = await ADiary(new InMemoryEntryStore([physics, AnEntry("German", daysAgo: 2)]));
        diary.ShowTag(new Tag("physics"));
        diary.StartFilteredReview();
        diary.Session!.Finish();

        diary.StartReview();

        var review = Assert.IsType<ReviewViewModel>(diary.Session);
        Assert.True(diary.Filter.IsOn);
        Assert.Null(review.About);
        Assert.Equal(2, (await AnswerTheWholeSession(review, ReviewOutcome.Pass)).Count);
    }

    [Fact]
    public async Task OfferFreePracticeOnceNothingIsReady()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", daysAgo: 0)]));
        diary.StartReview();
        Assert.True(diary.Session!.OffersPractice);

        diary.Session.Practise();

        Assert.Null(diary.Session);
        Assert.NotNull(diary.PracticeStart);
    }

    [Fact]
    public async Task NotOfferFreePracticeWhileThereIsMoreToDoOrNothingToPractise()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(11)));
        Assert.False(review.OffersPractice);
        await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        Assert.False(review.OffersPractice);

        Assert.False((await AReview(new InMemoryEntryStore([]))).OffersPractice);
    }

    [Fact]
    public async Task RecordAPassAndMoveTheEntryUpABox()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]);
        var review = await AReview(store);
        var entry = review.CurrentEntry!;

        await review.AnswerAsync(ReviewOutcome.Pass);

        Assert.Equal(
            new ReviewRecord(Today, ReviewOutcome.Pass, 1, 2, IsPractice: false),
            Assert.Single(store.HistoryOf(entry.Id)));
        Assert.Equal(2, entry.ReviewState.Box);
    }

    [Fact]
    public async Task SaveTheBoxAndTheHistoryTogether()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]);
        var review = await AReview(store);

        await review.AnswerAsync(ReviewOutcome.Pass);

        Assert.Equal([nameof(IEntryStore.RecordReviewAsync)], store.Calls);
    }

    [Fact]
    public async Task RecordNothingWhenDoneForNow()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]);
        var diary = await ADiary(store);
        diary.StartReview();

        diary.Session!.Finish();

        Assert.Null(diary.Session);
        Assert.Empty(store.Calls);
    }

    [Fact]
    public async Task CarryOnWhereItWasOnceAnEntryIsTagged()
    {
        var store = new InMemoryEntryStore(ReadyEntries(3));
        var review = await AReview(store);
        var entry = review.CurrentEntry!;
        var state = entry.ReviewState;
        review.Reveal();

        review.StartTagging();
        review.Tagging!.Tags = "chemistry";
        await review.Tagging.SaveAsync();

        Assert.False(review.IsTagging);
        Assert.Same(entry, review.CurrentEntry);
        Assert.True(review.IsRevealed);
        Assert.Equal(state, entry.ReviewState);
        Assert.Empty(store.HistoryOf(entry.Id));
        var rest = await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        Assert.Equal(3, rest.Count);
    }

    [Fact]
    public async Task ShowTheNewTagsAtOnce()
    {
        var review = await AReview(new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]));
        review.StartTagging();
        review.Tagging!.Tags = "chemistry";
        var announced = new List<string?>();
        review.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await review.Tagging.SaveAsync();

        Assert.Equal([new Tag("chemistry")], review.Tags);
        Assert.Contains(nameof(ReviewViewModel.Tags), announced);
    }

    [Fact]
    public async Task ShowNoTagsOnceTheSessionIsOver()
    {
        var entry = AnEntry("Q", daysAgo: 1);
        entry.SetTags([new Tag("chemistry")]);
        var review = await AReview(new InMemoryEntryStore([entry]));
        Assert.Equal([new Tag("chemistry")], review.Tags);

        await review.AnswerAsync(ReviewOutcome.Pass);

        Assert.Empty(review.Tags);
    }

    // The list is behind the review, and would go on showing the old tags.
    [Fact]
    public async Task TellTheListToDrawATaggedEntryAgain()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]));
        diary.SelectedEntry = null;
        var redrawn = new List<object?>();
        diary.Entries.CollectionChanged += (_, e) => redrawn.Add(e.NewItems?[0]);
        diary.StartReview();
        diary.Session!.StartTagging();
        diary.Session.Tagging!.Tags = "chemistry";

        await diary.Session.Tagging.SaveAsync();

        Assert.Equal(new object?[] { diary.Entries[0] }, redrawn);
        Assert.Null(diary.SelectedEntry);
    }

    [Fact]
    public async Task AskOnlyEntriesThatHaveAQuestion()
    {
        var review = await AReview(new InMemoryEntryStore(
            [AnEntry("", daysAgo: 1, body: "A"), AnEntry("Q", daysAgo: 1), AnEntry(" ", daysAgo: 1, body: "B")]));

        Assert.Equal("Q", review.Prompt);
        await review.AnswerAsync(ReviewOutcome.Pass);

        Assert.True(review.IsSessionOver);
        Assert.False(review.CanKeepGoing);
        Assert.True(review.OffersPractice);
    }

    [Fact]
    public async Task OfferNoPracticeWhenNothingHasAQuestion()
    {
        var review = await AReview(new InMemoryEntryStore([AnEntry("", daysAgo: 1, body: "A")]));

        Assert.True(review.IsSessionOver);
        Assert.False(review.OffersPractice);
    }

    [Fact]
    public async Task SayWhenATitledEntryWasWritten()
    {
        var review = await AReview(new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]));

        Assert.Equal("Q", review.Prompt);
        Assert.Equal("You wrote this on Thursday 8 October 2026", review.WrittenOn);
    }

    [Fact]
    public async Task OfferOnlyWhatCanBeDoneNow()
    {
        var review = await AReview(new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]));
        Assert.Equal((true, false, false, true), Offers(review));

        review.Reveal();
        Assert.Equal((false, true, false, true), Offers(review));

        // A 1 typed into the tags box must not pass the entry.
        review.StartTagging();
        Assert.Equal((false, false, false, false), Offers(review));

        review.Tagging!.Cancel();
        await review.AnswerAsync(ReviewOutcome.Pass);
        Assert.Equal((false, false, true, true), Offers(review));

        static (bool Reveal, bool Answer, bool Undo, bool Finish) Offers(ReviewViewModel review) =>
            (review.CanReveal, review.CanAnswer, review.CanUndo, review.CanFinish);
    }

    [Theory]
    [InlineData(1, ReviewOutcome.Pass, "Passed. Back in a week.")]
    [InlineData(2, ReviewOutcome.Pass, "Passed. Back in a month.")]
    [InlineData(3, ReviewOutcome.Pass, "Passed. Back in 6 months.")]
    [InlineData(5, ReviewOutcome.Pass, "Passed. Back in a year.")]
    [InlineData(5, ReviewOutcome.Fail, "Failed. Back tomorrow.")]
    public async Task SayWhatAnAnswerDid(int box, ReviewOutcome outcome, string expected)
    {
        var entry = AnEntry("Q", daysAgo: 800);
        entry.ApplyReview(new ReviewState(box, Today.AddDays(-700)));
        var review = await AReview(new InMemoryEntryStore([entry]));

        await review.AnswerAsync(outcome);

        Assert.Equal(expected, review.LatestAnswer);
    }

    [Fact]
    public async Task BringAnUndoneEntryBackWithItsAnswerShowing()
    {
        var store = new InMemoryEntryStore(ReadyEntries(3));
        var review = await AReview(store);
        var entry = review.CurrentEntry!;
        var state = entry.ReviewState;
        review.Reveal();
        await review.AnswerAsync(ReviewOutcome.Fail);

        await review.UndoAsync();

        Assert.Same(entry, review.CurrentEntry);
        Assert.True(review.IsRevealed);
        Assert.Equal(state, entry.ReviewState);
        Assert.Empty(store.HistoryOf(entry.Id));
    }

    [Fact]
    public async Task KeepOnlyTheAnswerGivenAfterAnUndo()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]);
        var review = await AReview(store);
        var entry = review.CurrentEntry!;
        await review.AnswerAsync(ReviewOutcome.Fail);
        await review.UndoAsync();

        await review.AnswerAsync(ReviewOutcome.Pass);

        Assert.Equal(ReviewOutcome.Pass, Assert.Single(store.HistoryOf(entry.Id)).Outcome);
        Assert.Equal(2, entry.ReviewState.Box);
    }

    [Fact]
    public async Task UndoTheLastAnswerOfASession()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(11)));
        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        Assert.True(review.CanKeepGoing);

        await review.UndoAsync();

        Assert.False(review.IsSessionOver);
        Assert.False(review.CanKeepGoing);
        Assert.Same(served[^1], review.CurrentEntry);
    }

    [Fact]
    public async Task UndoTheLastAnswerOnceKeptGoing()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(11)));
        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        review.KeepGoing();
        var next = review.CurrentEntry;

        await review.UndoAsync();
        Assert.Same(served[^1], review.CurrentEntry);

        await review.AnswerAsync(ReviewOutcome.Pass);
        Assert.Same(next, review.CurrentEntry);
    }

    [Fact]
    public async Task ServeEveryEntryOnceMoreAfterAnUndo()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(3)));
        await review.AnswerAsync(ReviewOutcome.Fail);

        await review.UndoAsync();

        var served = await AnswerTheWholeSession(review, ReviewOutcome.Pass);
        Assert.Equal(3, served.Distinct().Count());
        Assert.Equal(3, served.Count);
    }

    [Fact]
    public async Task UndoOnlyTheLatestAnswer()
    {
        var review = await AReview(new InMemoryEntryStore(ReadyEntries(3)));
        await review.AnswerAsync(ReviewOutcome.Pass);
        await review.AnswerAsync(ReviewOutcome.Pass);

        await review.UndoAsync();

        Assert.False(review.CanUndo);
        Assert.Null(review.LatestAnswer);
        await Assert.ThrowsAsync<InvalidOperationException>(review.UndoAsync);
    }

    [Fact]
    public async Task KeepTagsGivenBeforeAnUndo()
    {
        var store = new InMemoryEntryStore([AnEntry("Q", daysAgo: 1)]);
        var review = await AReview(store);
        review.StartTagging();
        review.Tagging!.Tags = "chemistry";
        await review.Tagging.SaveAsync();
        await review.AnswerAsync(ReviewOutcome.Fail);

        await review.UndoAsync();

        Assert.Equal([new Tag("chemistry")], review.Tags);
    }

    // 00:30 at +02:00, as in DiaryViewModelShould: the local day is the 9th.
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));
    private static readonly DateOnly Today = new(2026, 10, 9);

    private static Task<DiaryViewModel> ADiary(InMemoryEntryStore store, ISessionSize? size = null) =>
        DiaryViewModel.LoadAsync(
            store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), size ?? new FakeSessionSize(), new FakeGuideKeeper());

    private static async Task<ReviewViewModel> AReview(InMemoryEntryStore store, int size = SessionSizes.Default)
    {
        var entries = new FakeSessionSize();
        await entries.UseAsync(size);
        var diary = await ADiary(store, entries);
        diary.StartReview();
        return Assert.IsType<ReviewViewModel>(diary.Session);
    }

    private static async Task<List<Entry>> AnswerTheWholeSession(
        ReviewViewModel review, ReviewOutcome outcome)
    {
        var served = new List<Entry>();
        while (review.CurrentEntry is not null)
        {
            served.Add(review.CurrentEntry);
            await review.AnswerAsync(outcome);
        }

        return served;
    }

    private static Entry[] ReadyEntries(int count) =>
        Enumerable.Range(0, count)
            .Select(i => AnEntry($"#{i}", daysAgo: i + 1))
            .ToArray();

    private static Entry AnEntry(string title, int daysAgo, string body = "Body")
    {
        var createdAt = Now.AddDays(-daysAgo);
        return Entry.Create(title, body, DateOnly.FromDateTime(createdAt.DateTime), createdAt);
    }
}
