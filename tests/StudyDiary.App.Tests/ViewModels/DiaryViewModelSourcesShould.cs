// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>Sources on entries: given, changed, shown and filtered by.</summary>
public class DiaryViewModelSourcesShould : PaperTests
{
    private readonly Paper _edge = APaper("Edge transport in thin films", Edge);
    private readonly Paper _talk = APaper("A talk", daysAgo: 1);

    // Writing

    [Fact]
    public async Task AskForNoSourceInADiaryWithoutPapers()
    {
        var diary = await ADiary([AnEntry("One")]);
        diary.StartNewEntry();

        Assert.False(diary.CanAddSource);
        Assert.False(diary.Writing!.Source.HasChoices);
        Assert.False(diary.Filter.HasPapers);
    }

    [Fact]
    public async Task AskForNoSourceOfALogPost()
    {
        var diary = await ADiary([], _edge);

        diary.DailyLog.Write();

        Assert.False(diary.Writing!.Source.HasChoices);
    }

    [Fact]
    public async Task SaveANewEntryWithItsSource()
    {
        var diary = await ADiary([], _edge, _talk);
        diary.StartNewEntry();
        var sheet = diary.Writing!;
        Assert.Equal(["No source", "Author 2024", "A talk"], sheet.Source.Choices.Select(choice => choice.Name));
        sheet.Title = "Why?";
        sheet.Source.Selected = sheet.Source.Choices[1];
        sheet.Source.Page = 3;

        await sheet.SaveAsync();

        Assert.Equal(From(_edge, 3), diary.SelectedEntry!.Source);
        Assert.Equal("Author 2024, p. 3", diary.SelectedSource?.Text);

        diary.StartNewEntry();
        Assert.False(diary.Writing!.Source.HasSource);
    }

    [Fact]
    public async Task OfferAPaperAddedWhileAnEntryIsPutAside()
    {
        var diary = await ADiary([], _edge);
        diary.StartNewEntry();
        diary.Writing!.Source.Selected = diary.Writing.Source.Choices[1];
        diary.Writing.Cancel();
        diary.Papers.Add();
        diary.PaperSheet!.Title = "New";
        await diary.PaperSheet.SaveAsync();

        diary.StartNewEntry();

        Assert.Equal(3, diary.Writing!.Source.Choices.Count);
        Assert.Same(_edge, diary.Writing.Source.Selected?.Paper);
    }

    [Fact]
    public async Task ChangeASourceWithoutAnEditDate()
    {
        var entry = AnEntry("Why?", From(_edge, 3));
        var store = new InMemoryEntryStore([entry], papers: [_edge, _talk]);
        var diary = await ADiary(store);

        diary.StartEdit();
        diary.Writing!.Source.Page = 4;
        await diary.Writing.SaveAsync();

        Assert.Equal(From(_edge, 4), entry.Source);
        Assert.Null(entry.ModifiedAt);
        Assert.Equal([nameof(store.UpdateAsync)], store.Calls);
        Assert.Equal("Author 2024, p. 4", diary.SelectedSource?.Text);
    }

    [Fact]
    public async Task KeepTheNameOfADeletedPaperThroughAnEdit()
    {
        var source = Source.FromDeleted("Lost 2020, Gone", 7, isAnswer: true);
        var entry = AnEntry("Why?", source);
        var diary = await ADiary([entry], _edge);

        diary.StartEdit();
        Assert.Equal("Lost 2020, Gone", diary.Writing!.Source.Selected?.Name);
        diary.Writing.Body = "More";
        await diary.Writing.SaveAsync();

        Assert.Equal(source, entry.Source);
    }

    [Fact]
    public async Task RememberThatAnEntryIsThePapersAnswerOnlyForThatPaper()
    {
        var entry = AnEntry("What did it show?", From(_edge, isAnswer: true));
        var diary = await ADiary([entry], _edge, _talk);

        diary.StartEdit();
        diary.Writing!.Source.Page = 2;
        await diary.Writing.SaveAsync();
        Assert.True(entry.Source!.IsAnswer);

        diary.StartEdit();
        diary.Writing!.Source.Selected = diary.Writing.Source.Choices.Single(choice => choice.Paper == _talk);
        await diary.Writing.SaveAsync();
        Assert.False(entry.Source!.IsAnswer);
    }

    // On the page

    [Fact]
    public async Task GiveASourceFromThePage()
    {
        var entry = AnEntry("Why?");
        var diary = await ADiary([entry], _edge);
        Assert.True(diary.CanAddSource);

        diary.StartSourcing();
        Assert.False(diary.CanChooseAction);
        diary.Sourcing!.Picker.Selected = diary.Sourcing.Picker.Choices[1];
        await diary.Sourcing.SaveAsync();

        Assert.Null(diary.Sourcing);
        Assert.False(diary.CanAddSource);
        Assert.Equal(From(_edge), entry.Source);
        Assert.Equal("Author 2024", diary.SelectedSource?.Text);
        Assert.Single(diary.Papers.EntriesFromIt);
    }

    [Fact]
    public async Task OpenOneBoxAtATimeOnThePage()
    {
        var diary = await ADiary([AnEntry("Why?")], _edge);

        diary.StartSourcing();
        Assert.False(diary.CanAddSource);
        diary.StartTagging();
        Assert.Null(diary.Sourcing);
        Assert.True(diary.CanAddSource);

        diary.StartSourcing();
        Assert.Null(diary.Tagging);
    }

    [Fact]
    public async Task ForgetAHalfGivenSourceWhenAnotherEntryIsChosen()
    {
        var diary = await ADiary([AnEntry("One"), AnEntry("Two", daysAgo: 1)], _edge);
        diary.StartSourcing();

        diary.SelectedRow = diary.Rows[1];

        Assert.Null(diary.Sourcing);
    }

    [Fact]
    public async Task GoToThePageOfAPaperWithoutAPdf()
    {
        var diary = await ADiary([AnEntry("Why?", From(_talk))], _edge, _talk);
        diary.Papers.Words = "edge";

        await diary.OpenSourceAsync();

        Assert.True(diary.ShowsPapers);
        Assert.Same(_talk, diary.Papers.SelectedRow?.Paper);
    }

    [Fact]
    public async Task OpenThePdfAtThePageOfTheEntry()
    {
        var paper = APaper("Edge", Edge, new PdfFile("one.pdf", "edge.pdf"));
        var store = new InMemoryEntryStore([AnEntry("Why?", From(paper, 3))], papers: [paper]);
        store.PaperFiles.Kept.Add("one.pdf");
        var diary = await ADiary(store);

        await diary.OpenSourceAsync();

        Assert.Equal(3, diary.Reader?.Page);
        Assert.Equal("Diary", diary.Reader?.BackText);
        Assert.False(diary.IsBrowsing);

        await diary.Reader!.CloseAsync();

        Assert.True(diary.ShowsEntries);
        Assert.True(diary.IsBrowsing);
    }

    [Fact]
    public async Task GoToThePageOfAPaperWhosePdfIsMissing()
    {
        var paper = APaper("Edge", Edge, new PdfFile("gone.pdf", "edge.pdf"));
        var diary = await ADiary([AnEntry("Why?", From(paper, 3))], _talk, paper);

        await diary.OpenSourceAsync();

        Assert.True(diary.ShowsPapers);
        Assert.Same(paper, diary.Papers.SelectedRow?.Paper);
        Assert.Contains("edge.pdf is missing", diary.Papers.Problem);
    }

    [Fact]
    public async Task ShowOnePlaceAtATime()
    {
        var diary = await ADiary([], _edge);

        diary.OpenPapers();
        Assert.Equal((false, false, true), (diary.ShowsEntries, diary.ShowsDailyLog, diary.ShowsPapers));

        diary.OpenDailyLog();
        Assert.Equal((false, true, false), (diary.ShowsEntries, diary.ShowsDailyLog, diary.ShowsPapers));

        diary.ShowWholeDiary();
        Assert.Equal((true, false, false), (diary.ShowsEntries, diary.ShowsDailyLog, diary.ShowsPapers));
    }

    [Fact]
    public async Task KeepTheDiaryOutOfReachBehindThePaperSheet()
    {
        var diary = await ADiary([]);

        diary.Papers.Add();

        Assert.False(diary.IsBrowsing);
        diary.PaperSheet!.Cancel();
        Assert.True(diary.IsBrowsing);
    }

    // Filtering

    [Fact]
    public async Task ShowOnlyWhatCameFromAPaper()
    {
        var diary = await ADiary(
            [AnEntry("One", From(_edge)), AnEntry("Two", From(_talk)), AnEntry("Three")], _edge, _talk);
        diary.Filter.Words = "three";
        diary.OpenPapers();

        diary.Papers.ShowInDiary();

        Assert.True(diary.ShowsEntries);
        Assert.Equal("One", TextOf(Assert.Single(diary.Rows).Headline));
        Assert.Equal("Filter: from Author 2024", diary.Filter.Description);

        diary.ShowWholeDiary();
        Assert.Equal(3, diary.Rows.Count);
        Assert.False(diary.Filter.IsOn);
    }

    [Fact]
    public async Task LetGoOfADeletedPaperAndStayAmongThePapers()
    {
        var diary = await ADiary([AnEntry("One", From(_edge)), AnEntry("Two")], _edge, _talk);
        diary.Papers.ShowInDiary();
        diary.OpenPapers();

        diary.Papers.AskToDelete();
        await diary.Papers.DeleteAsync();

        Assert.True(diary.ShowsPapers);
        Assert.False(diary.Filter.IsOn);
        Assert.Equal(2, diary.Rows.Count);
    }

    [Fact]
    public async Task KeepTheFilterWhenItsPaperIsRenamed()
    {
        var diary = await ADiary([AnEntry("One", From(_talk)), AnEntry("Two")], _talk);
        diary.Papers.ShowInDiary();
        diary.Papers.Edit();
        diary.PaperSheet!.Title = "The talk";
        await diary.PaperSheet.SaveAsync();

        Assert.Equal("Filter: from The talk", diary.Filter.Description);
        Assert.Single(diary.Rows);
    }

    // Review

    [Fact]
    public async Task OpenThePaperFromAReviewOnlyOnceTheAnswerShows()
    {
        var paper = APaper("Edge", Edge, new PdfFile("one.pdf", "edge.pdf"));
        var store = new InMemoryEntryStore([AnEntry("Why?", From(paper, 3), daysAgo: 5)], papers: [paper]);
        store.PaperFiles.Kept.Add("one.pdf");
        var diary = await ADiary(store);
        diary.StartReview();
        var session = diary.Session!;

        await session.OpenSourceAsync();
        Assert.Null(diary.Reader);

        session.Reveal();
        Assert.Equal("Author 2024, p. 3", session.Source?.Text);
        await session.OpenSourceAsync();

        Assert.Equal(3, diary.Reader?.Page);
        Assert.False(diary.ShowsSession);
        Assert.False(diary.Reader!.CanOpenEntries);

        await diary.Reader.CloseAsync();

        Assert.True(diary.ShowsSession);
        Assert.False(diary.ShowsDiary);
        Assert.True(diary.Session?.IsRevealed);
    }

    [Fact]
    public async Task ForgetAProblemWithAPaperOnTheNextEntry()
    {
        var paper = APaper("Edge", Edge, new PdfFile("gone.pdf", "edge.pdf"));
        var diary = await ADiary([AnEntry("Why?", From(paper), daysAgo: 5)], paper);
        diary.StartReview();
        diary.Session!.Reveal();
        await diary.Session.OpenSourceAsync();
        Assert.Contains("edge.pdf is missing", diary.Session.SourceProblem);

        await diary.Session.AnswerAsync(ReviewOutcome.Pass);

        Assert.Null(diary.Session.SourceProblem);
        Assert.Null(diary.Session.Source);
    }

    // Bringing back

    [Fact]
    public async Task TakeBackThePaperWithAnEntryThatLostIt()
    {
        var entry = AnEntry("Back", From(_talk));
        Keeper.Copies.Add(new KeptCopy(BackupFile.At("/2026-10-02_10-00-00+0000.zip"), "Backup"));
        Keeper.LostEntries.Add(new LostEntryOffer(entry, _talk, () => Task.CompletedTask));
        var diary = await ADiary([], _edge);
        await diary.OpenYourDataAsync();
        var yourData = diary.YourData!;
        yourData.Copies.Selected = yourData.Copies.Rows[0];
        await yourData.FindLostEntriesAsync();
        yourData.SelectedLostEntry = yourData.LostEntries[0];

        await yourData.BringBackAsync();

        Assert.Equal([_edge, _talk], diary.Papers.All);
        Assert.Equal("A talk", diary.Papers.NoteOf(entry)?.Text);
    }
}
