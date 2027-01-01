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

public class PracticeViewModelShould
{
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));
    private static readonly DateOnly Today = new(2026, 10, 9);

    [Fact]
    public async Task ServeEveryEntryReadyOrNot()
    {
        var diary = await ADiary(new InMemoryEntryStore(Entries(12)));

        var served = await AnswerAll(Practise(diary, PracticeOrder.Shuffled));

        Assert.Equal(12, served.Distinct().Count());
        Assert.Equal(12, served.Count);
    }

    [Theory]
    [InlineData(ReviewOutcome.Pass)]
    [InlineData(ReviewOutcome.Fail)]
    public async Task RecordAnAnswerAndLeaveTheScheduleAlone(ReviewOutcome outcome)
    {
        var entry = Entries(1)[0];
        var state = new ReviewState(3, Today.AddDays(-2));
        entry.ApplyReview(state);
        var store = new InMemoryEntryStore([entry]);
        var practice = Practise(await ADiary(store), PracticeOrder.Shuffled);

        await practice.AnswerAsync(outcome);

        Assert.Equal(state, entry.ReviewState);
        Assert.Equal(
            new ReviewRecord(Today, outcome, 3, 3, IsPractice: true),
            Assert.Single(store.HistoryOf(entry.Id)));
        Assert.Equal([nameof(IEntryStore.AppendReviewAsync)], store.Calls);
    }

    // Practising a ready entry must not use up its turn (DESIGN §4).
    [Fact]
    public async Task LeaveAReadyEntryReady()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Ready", daysAgo: 1)]));
        await AnswerAll(Practise(diary, PracticeOrder.Shuffled));
        diary.Session!.Finish();

        diary.StartReview();

        Assert.Equal("Ready", diary.Session!.CurrentEntry?.Title);
    }

    [Fact]
    public async Task PractiseOnlyWhatTheListShows()
    {
        var entries = Entries(6);
        entries[1].SetTags([new Tag("physics")]);
        entries[4].SetTags([new Tag("physics")]);
        var diary = await ADiary(new InMemoryEntryStore(entries));
        diary.ShowTag(new Tag("physics"));

        var practice = Practise(diary, PracticeOrder.NewestFirst);

        Assert.Equal("Free practice. Filter: #physics", practice.About);
        Assert.Equal(["#1", "#4"], TitlesOf(await AnswerAll(practice)));
    }

    [Theory]
    [InlineData(PracticeOrder.NewestFirst, "#0", "#1", "#2")]
    [InlineData(PracticeOrder.OldestFirst, "#2", "#1", "#0")]
    public async Task ServeByDateWhenAskedTo(PracticeOrder order, params string[] expected)
    {
        var diary = await ADiary(new InMemoryEntryStore(Entries(3)));

        Assert.Equal(expected, TitlesOf(await AnswerAll(Practise(diary, order))));
    }

    [Fact]
    public async Task DrawAHandfulAndThenAnother()
    {
        var diary = await ADiary(new InMemoryEntryStore(Entries(40)));
        var practice = Practise(diary, PracticeOrder.Handful);

        var first = await AnswerAll(practice);
        Assert.True(practice.CanKeepGoing);
        Assert.Equal("Another handful", practice.KeepGoingText);
        practice.KeepGoing();
        var second = await AnswerAll(practice);

        Assert.Equal((10, 10), (first.Distinct().Count(), second.Distinct().Count()));
        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task GoThroughAllOfThemOnceMore()
    {
        var diary = await ADiary(new InMemoryEntryStore(Entries(3)));
        var practice = Practise(diary, PracticeOrder.OldestFirst);
        await AnswerAll(practice);

        practice.KeepGoing();

        Assert.Equal(["#2", "#1", "#0"], TitlesOf(await AnswerAll(practice)));
    }

    [Fact]
    public async Task TakeBackTheLatestAnswer()
    {
        var store = new InMemoryEntryStore(Entries(2));
        var practice = Practise(await ADiary(store), PracticeOrder.NewestFirst);
        var entry = practice.CurrentEntry!;
        var state = entry.ReviewState;
        await practice.AnswerAsync(ReviewOutcome.Fail);
        Assert.Equal("Failed, as practice only.", practice.LatestAnswer);

        await practice.UndoAsync();

        Assert.Same(entry, practice.CurrentEntry);
        Assert.True(practice.IsRevealed);
        Assert.Equal(state, entry.ReviewState);
        Assert.Empty(store.HistoryOf(entry.Id));
    }

    // Taking the tag away on the way must not cut the session short.
    [Fact]
    public async Task ServeTheRestWhenAnEntryLosesTheTagAskedFor()
    {
        var entries = Entries(3);
        foreach (var entry in entries)
            entry.SetTags([new Tag("physics")]);
        var diary = await ADiary(new InMemoryEntryStore(entries));
        diary.ShowTag(new Tag("physics"));
        var practice = Practise(diary, PracticeOrder.NewestFirst);
        practice.StartTagging();
        practice.Tagging!.Tags = "";
        await practice.Tagging.SaveAsync();

        Assert.Equal(3, (await AnswerAll(practice)).Count);
    }

    [Fact]
    public async Task AskHowToPractiseBeforeStarting()
    {
        var diary = await ADiary(new InMemoryEntryStore(Entries(1)));

        diary.AskHowToPractise();
        Assert.False(diary.IsBrowsing);
        Assert.True(diary.ShowsDiary);
        Assert.Null(diary.Session);

        diary.PracticeStart!.Cancel();
        Assert.True(diary.IsBrowsing);
        Assert.Null(diary.PracticeStart);
    }

    [Fact]
    public async Task NotStartWithNothingToPractise()
    {
        var empty = await ADiary(new InMemoryEntryStore([]));
        empty.AskHowToPractise();
        Assert.False(empty.PracticeStart!.CanStart);

        var filtered = await ADiary(new InMemoryEntryStore(Entries(1)));
        filtered.Filter.Words = "phonon";
        filtered.AskHowToPractise();
        Assert.False(filtered.PracticeStart!.CanStart);
        Assert.Equal("Filter: “phonon”. No entry with a question matches it.", filtered.PracticeStart.What);
    }

    private static Task<DiaryViewModel> ADiary(InMemoryEntryStore store) =>
        DiaryViewModel.LoadAsync(
            store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());

    [Fact]
    public async Task AskOnlyEntriesThatHaveAQuestion()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("", daysAgo: 1), AnEntry("Q", daysAgo: 2)]));

        var served = await AnswerAll(Practise(diary, PracticeOrder.Shuffled));

        Assert.Equal(["Q"], TitlesOf(served));
    }

    [Fact]
    public async Task NotStartWhenNothingHasAQuestion()
    {
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("", daysAgo: 1)]));

        diary.AskHowToPractise();

        Assert.False(diary.PracticeStart!.CanStart);
    }

    // Tags, chosen before it starts

    [Fact]
    public async Task PractiseOnlyTheTagsThatArePressed()
    {
        var diary = await ADiary(new InMemoryEntryStore(TaggedEntries()));
        diary.AskHowToPractise();
        var start = diary.PracticeStart!;
        Assert.Equal(["#chemistry", "#optics", "#physics"], start.Tags.Select(tag => tag.Name));

        Press(start, "#chemistry");
        Press(start, "#optics");
        Assert.Equal("Tags: #chemistry or #optics", start.What);
        start.Selected = start.Choices[2];
        start.Start();

        Assert.Equal("Free practice. Tags: #chemistry or #optics", diary.Session!.About);
        Assert.Equal(["#0", "#2"], TitlesOf(await AnswerAll(diary.Session)));
        Assert.False(diary.Filter.IsOn);
    }

    [Fact]
    public async Task PractiseEverythingOnceTheTagIsPressedAgain()
    {
        var diary = await ADiary(new InMemoryEntryStore(TaggedEntries()));
        diary.AskHowToPractise();
        Press(diary.PracticeStart!, "#optics");
        Press(diary.PracticeStart!, "#optics");

        diary.PracticeStart!.Start();

        Assert.Equal("Free practice", diary.Session!.About);
        Assert.Equal(4, (await AnswerAll(diary.Session)).Count);
    }

    [Fact]
    public async Task NarrowWhatTheListShowsFurtherWithATag()
    {
        var diary = await ADiary(new InMemoryEntryStore(TaggedEntries()));
        diary.ShowTag(new Tag("physics"));
        diary.AskHowToPractise();
        // Every entry of the list is about physics, so that tag would change nothing.
        Assert.Equal("#optics", Assert.Single(diary.PracticeStart!.Tags).Name);

        Press(diary.PracticeStart, "#optics");
        diary.PracticeStart.Start();

        Assert.Equal("Free practice. Filter: #physics, #optics", diary.Session!.About);
        Assert.Equal(["#0"], TitlesOf(await AnswerAll(diary.Session)));
    }

    [Fact]
    public async Task ChooseFromTheWholeDiaryAndLeaveTheListAsItIs()
    {
        var diary = await ADiary(new InMemoryEntryStore(TaggedEntries()));
        diary.ShowTag(new Tag("physics"));
        diary.AskHowToPractise();
        var start = diary.PracticeStart!;
        Assert.True(start.IsFiltered);

        start.UseWholeDiary();
        Assert.False(start.IsFiltered);
        Press(start, "#chemistry");
        start.Start();

        Assert.Equal(["#2"], TitlesOf(await AnswerAll(diary.Session!)));
        Assert.Equal("Filter: #physics", diary.Filter.Description);
    }

    [Fact]
    public async Task HaveAWayOnWhenTheFilterShowsNothing()
    {
        var diary = await ADiary(new InMemoryEntryStore(TaggedEntries()));
        diary.Filter.Words = "phonon";
        diary.AskHowToPractise();
        Assert.False(diary.PracticeStart!.CanStart);

        diary.PracticeStart.UseWholeDiary();

        Assert.True(diary.PracticeStart.CanStart);
    }

    [Fact]
    public async Task PractiseATagThatWasFoundByTyping()
    {
        var diary = await ADiary(new InMemoryEntryStore(TaggedEntries()));
        diary.AskHowToPractise();
        var start = diary.PracticeStart!;

        start.TagFinder.Words = "chem";
        start.TagFinder.TurnTheFirst();
        start.Start();

        Assert.Equal("Free practice. Tags: #chemistry", diary.Session!.About);
    }

    [Fact]
    public async Task NotOfferATagThatNoQuestionHas()
    {
        var thought = AnEntry("", daysAgo: 1);
        thought.SetTags([new Tag("loose")]);
        var diary = await ADiary(new InMemoryEntryStore([thought, AnEntry("Q", daysAgo: 2)]));

        diary.AskHowToPractise();

        Assert.False(diary.PracticeStart!.HasTags);
    }

    private static void Press(PracticeStartViewModel start, string tag) =>
        start.Tags.Single(choice => choice.Name == tag).Turn();

    private static Entry[] TaggedEntries()
    {
        var entries = Entries(4);
        entries[0].SetTags([new Tag("physics"), new Tag("optics")]);
        entries[1].SetTags([new Tag("physics")]);
        entries[2].SetTags([new Tag("chemistry")]);
        return entries;
    }

    private static PracticeViewModel Practise(DiaryViewModel diary, PracticeOrder order)
    {
        diary.AskHowToPractise();
        var start = diary.PracticeStart!;
        start.Selected = start.Choices.Single(choice => choice.Order == order);
        start.Start();
        Assert.Null(diary.PracticeStart);
        return Assert.IsType<PracticeViewModel>(diary.Session);
    }

    private static async Task<List<Entry>> AnswerAll(SessionViewModel session)
    {
        var served = new List<Entry>();
        while (session.CurrentEntry is not null)
        {
            served.Add(session.CurrentEntry);
            await session.AnswerAsync(ReviewOutcome.Pass);
        }

        return served;
    }

    private static IEnumerable<string> TitlesOf(IEnumerable<Entry> entries) =>
        entries.Select(entry => entry.Title);

    // Entry #i was written i days ago, so #0 is not ready yet.
    private static Entry[] Entries(int count) =>
        [.. Enumerable.Range(0, count).Select(i => AnEntry($"#{i}", daysAgo: i))];

    private static Entry AnEntry(string title, int daysAgo)
    {
        var createdAt = Now.AddDays(-daysAgo);
        return Entry.Create(title, "Body", DateOnly.FromDateTime(createdAt.DateTime), createdAt);
    }
}
