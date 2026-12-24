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

/// <summary>Reviewing figures of which parts are hidden (DESIGN §9).</summary>
public class ReviewViewModelHiddenPartsShould
{
    private const string Figure = "![phases](a3f2c9d1b07e.png \"hidden: 10 10 20 10\")";
    private const string Plain = "![phases](a3f2c9d1b07e.png)";

    [Fact]
    public async Task ShowAFigureOfTheAnswerWithTheQuestion()
    {
        var review = await AReview("Which phases?", $"Iron and carbon.\n\n- {Figure}\n\n{Plain}");

        Assert.Equal("Which phases?", review.Prompt);
        Assert.Equal(Figure, review.HiddenFigures);
        Assert.True(review.HasCoveredParts);
        Assert.True(review.HasCoveredAnswer);
    }

    [Fact]
    public async Task CoverNothingOnceTheAnswerShows()
    {
        var review = await AReview("Which phases?", Figure);

        review.Reveal();

        Assert.False(review.HasCoveredParts);
        Assert.False(review.HasCoveredAnswer);
    }

    // There is nothing else to uncover, so nothing says that there is.
    [Theory]
    [InlineData("Which phases?", Figure)]
    [InlineData($"Which phases? {Figure}", "")]
    [InlineData("", Figure + "\n\n" + Figure)]
    public async Task CoverOnlyTheFigureWhenItIsAllThereIs(string title, string body)
    {
        var review = await AReview(title, body);

        Assert.True(review.HasCoveredParts);
        Assert.False(review.HasCoveredAnswer);
    }

    [Fact]
    public async Task CoverTheAnswerToAFigureInTheQuestion()
    {
        var review = await AReview($"Which phases? {Figure}", "Ferrite and austenite.");

        Assert.Equal("", review.HiddenFigures);
        Assert.True(review.HasCoveredParts);
        Assert.True(review.HasCoveredAnswer);
    }

    [Fact]
    public async Task AskWhatIsHiddenWhenThereIsNoQuestion()
    {
        var review = await AReview("", Figure);

        Assert.Equal("What is hidden here?", review.Prompt);
        Assert.Equal("You wrote this on Thursday 8 October 2026", review.WrittenOn);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ferrite and austenite.")]
    public async Task AskWhatIsHiddenWhenTheFigureIsTheWholeQuestion(string body)
    {
        var review = await AReview(Figure, body);

        Assert.Equal($"What is hidden here?\n\n{Figure}", review.Prompt);
        Assert.Equal("", review.HiddenFigures);
        Assert.Equal(body != "", review.HasCoveredAnswer);
    }

    [Fact]
    public async Task StillAskForTheGistOfANoteWithAFigureInIt()
    {
        var review = await AReview("", $"Cooling slowly gives pearlite.\n\n{Figure}");

        Assert.Equal("What did you write on Thursday 8 October 2026?", review.Prompt);
        Assert.Null(review.WrittenOn);
        Assert.Equal(Figure, review.HiddenFigures);
        Assert.True(review.HasCoveredAnswer);
    }

    [Theory]
    [InlineData("Which phases?", Plain)]
    [InlineData("Which phases?", "")]
    public async Task ShowNothingEarlyOfAnyOtherEntry(string title, string body)
    {
        var review = await AReview(title, body);

        Assert.Equal("", review.HiddenFigures);
        Assert.False(review.HasCoveredParts);
        Assert.True(review.HasCoveredAnswer);
    }

    // One entry, one ladder, however many parts are hidden (DESIGN §2).
    [Fact]
    public async Task MoveTheEntryAsAWhole()
    {
        var review = await AReview("", "![phases](a3f2c9d1b07e.png \"hidden: 10 10 20 10, 50 50 5 5, 80 80 5 5\")");
        var entry = review.CurrentEntry!;

        await review.AnswerAsync(ReviewOutcome.Pass);

        Assert.Equal(2, entry.ReviewState.Box);
        Assert.True(review.IsSessionOver);
    }

    private static async Task<ReviewViewModel> AReview(string title, string body)
    {
        var now = new DateTimeOffset(2026, 10, 9, 12, 0, 0, TimeSpan.FromHours(2));
        var written = now.AddDays(-1);
        var entry = Entry.Create(title, body, DateOnly.FromDateTime(written.DateTime), written);
        var diary = await DiaryViewModel.LoadAsync(
            new InMemoryEntryStore([entry]), new ManualTimeProvider(now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays());
        diary.StartReview();
        return Assert.IsType<ReviewViewModel>(diary.Session);
    }
}
