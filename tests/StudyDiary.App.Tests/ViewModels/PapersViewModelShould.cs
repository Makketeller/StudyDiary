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

namespace StudyDiary.App.Tests.ViewModels;

public class PapersViewModelShould : PaperTests
{
    // The list

    [Fact]
    public async Task ListTheLatestAddedPaperFirstAndShowIt()
    {
        var diary = await ADiary([], APaper("Old", daysAgo: 5), APaper("New"), APaper("Middle", daysAgo: 2));

        Assert.Equal(["New", "Middle", "Old"], diary.Papers.Rows.Select(row => TextOf(row.Headline)));
        Assert.Equal("New", diary.Papers.SelectedRow?.Title);
    }

    [Fact]
    public async Task KeepTheFormulasInATitleForTheListToDraw()
    {
        var diary = await ADiary([], APaper("On $E$"));

        Assert.Equal([new("On "), new("$E$", Latex: "E")], Assert.Single(diary.Papers.Rows).Headline);
    }

    [Fact]
    public async Task NameTheFirstAuthorsInTheListAndMoreOnThePage()
    {
        var diary = await ADiary([], APaper("Edge", Edge));

        var row = Assert.Single(diary.Papers.Rows);
        Assert.Equal("Anna Author and others · 2024", row.About);
        Assert.Equal("Anna Author, Bo Berg, Cy Ceder · Journal of Films · 2024", row.Details);
    }

    [Theory]
    [InlineData("berg", 1)]
    [InlineData("EDGE 2024", 1)]
    [InlineData("films", 1)]
    [InlineData("edge magnets", 0)]
    public async Task FindAPaperByEveryWordTyped(string words, int found)
    {
        var diary = await ADiary([], APaper("Something else", daysAgo: 1), APaper("Edge transport", Edge));

        diary.Papers.Words = words;

        Assert.Equal(found, diary.Papers.Rows.Length);
        Assert.Equal(found == 1, diary.Papers.SelectedRow is not null);
    }

    [Fact]
    public async Task SayWhatPapersAreForWhileThereAreNone()
    {
        var diary = await ADiary([]);

        Assert.False(diary.Papers.HasPapers);
        Assert.Contains("any PDF works", diary.Papers.EmptyPageText);
    }

    // Adding

    [Fact]
    public async Task AddAPaperFromItsPdfAndBibTeX()
    {
        var store = new InMemoryEntryStore([], papers: [APaper("Other", daysAgo: 1)]);
        var diary = await ADiary(store);
        diary.Papers.Words = "other";
        Files.Pdf = APdf();

        diary.Papers.Add();
        await diary.PaperSheet!.ChoosePdfAsync();
        diary.PaperSheet.BibTeX = Edge;
        await diary.PaperSheet.SaveAsync();

        Assert.Null(diary.PaperSheet);
        Assert.Equal([nameof(store.AddPaperAsync)], store.Calls);
        var paper = diary.Papers.SelectedRow!.Paper;
        Assert.Equal("Edge transport in thin films", paper.Title);
        Assert.Equal(new PdfFile(store.PaperFiles.Kept[0], "edge.pdf"), paper.Pdf);
        Assert.Equal(2, diary.Papers.Rows.Length);
    }

    [Fact]
    public async Task ShowAChangedPaperAsItIsNow()
    {
        var store = new InMemoryEntryStore([], papers: [APaper("Tpyo")]);
        var diary = await ADiary(store);

        diary.Papers.Edit();
        diary.PaperSheet!.Title = "Typo";
        await diary.PaperSheet.SaveAsync();

        Assert.Equal("Typo", diary.Papers.SelectedRow?.Title);
        Assert.Equal([nameof(store.UpdatePaperAsync)], store.Calls);
    }

    // What was written from it

    [Fact]
    public async Task ListWhatWasWrittenFromItInTheOrderOfItsPages()
    {
        var paper = APaper("Edge");
        var other = APaper("Other", daysAgo: 1);
        var diary = await ADiary(
            [
                AnEntry("Whole", From(paper)), AnEntry("Late", From(paper, 12)),
                AnEntry("Early", From(paper, 3)), AnEntry("Elsewhere", From(other, 1)), AnEntry("Nowhere"),
            ],
            paper, other);

        Assert.Equal(
            [("Early", "p. 3"), ("Late", "p. 12"), ("Whole", "")],
            diary.Papers.EntriesFromIt.Select(row => (TextOf(row.Headline), row.Page)));
    }

    [Fact]
    public async Task OpenAnEntryWrittenFromIt()
    {
        var paper = APaper("Edge");
        var entry = AnEntry("From it", From(paper));
        var diary = await ADiary([AnEntry("Other"), entry], paper);
        diary.OpenPapers();

        diary.Papers.EntriesFromIt[0].Open();

        Assert.True(diary.ShowsEntries);
        Assert.Same(entry, diary.SelectedEntry);
    }

    [Fact]
    public async Task WriteAnEntryThatIsListedOnThePageAtOnce()
    {
        var paper = APaper("Edge");
        var diary = await ADiary([], paper);
        diary.OpenPapers();

        diary.Papers.WriteFromIt();
        Assert.Same(paper, diary.Writing!.Source.Selected?.Paper);
        diary.Writing.Title = "Why?";
        diary.Writing.Source.Page = 3;
        await diary.Writing.SaveAsync();

        Assert.True(diary.ShowsPapers);
        Assert.Equal("p. 3", Assert.Single(diary.Papers.EntriesFromIt).Page);
        Assert.Equal(Source.From(paper.Id, 3, isAnswer: false), diary.Entries[0].Source);
    }

    [Fact]
    public async Task KeepWhatWasBegunFromEachPaperApart()
    {
        var diary = await ADiary([], APaper("One"), APaper("Two", daysAgo: 1));
        diary.Papers.WriteFromIt();
        diary.Writing!.Body = "Half a thought";
        diary.Writing.Cancel();

        diary.Papers.SelectedRow = diary.Papers.Rows[1];
        diary.Papers.WriteFromIt();
        Assert.Equal("", diary.Writing!.Body);
        diary.Writing.Cancel();

        diary.Papers.SelectedRow = diary.Papers.Rows[0];
        diary.Papers.WriteFromIt();
        Assert.Equal("Half a thought", diary.Writing!.Body);
    }

    [Fact]
    public async Task StartAfreshOnceWhatWasBegunIsSaved()
    {
        var diary = await ADiary([], APaper("One"));
        diary.Papers.WriteFromIt();
        diary.Writing!.Body = "A thought";
        await diary.Writing.SaveAsync();

        diary.Papers.WriteFromIt();

        Assert.Equal("", diary.Writing!.Body);
        Assert.NotNull(diary.Writing.Source.Selected?.Paper);
    }

    // The summary entry

    [Fact]
    public async Task OfferASummaryThatAsksAboutThePaperByNameUntilItIsWritten()
    {
        var paper = APaper("Edge");
        var diary = await ADiary([AnEntry("Other", From(paper))], paper);
        Assert.True(diary.Papers.OffersSummary);

        diary.Papers.WriteSummary();
        Assert.Equal("What did “Edge” show, and do I believe it?", diary.Writing!.Title);
        diary.Writing.Body = "Not yet.";
        await diary.Writing.SaveAsync();

        Assert.False(diary.Papers.OffersSummary);
        Assert.True(diary.Entries[0].Source!.IsAnswer);
        Assert.Equal(1, diary.Entries[0].ReviewState.Box);
    }

    [Fact]
    public async Task OfferTheSummaryAgainOnceItIsDeleted()
    {
        var paper = APaper("Edge");
        var diary = await ADiary([AnEntry("What did it show?", From(paper, isAnswer: true))], paper);
        Assert.False(diary.Papers.OffersSummary);

        diary.AskToDeleteEntry();
        await diary.DeleteEntryAsync();

        Assert.True(diary.Papers.OffersSummary);
    }

    [Fact]
    public async Task AskByTheNewNameAfterThePaperIsRenamed()
    {
        var diary = await ADiary([], APaper("Tpyo"));
        diary.Papers.WriteSummary();
        diary.Writing!.Cancel();
        diary.Papers.Edit();
        diary.PaperSheet!.Title = "Typo";
        await diary.PaperSheet.SaveAsync();

        diary.Papers.WriteSummary();

        Assert.Contains("“Typo”", diary.Writing!.Title);
    }

    // The PDF

    [Fact]
    public async Task ReadThePdfInTheApp()
    {
        var diary = await ADiary(WithPdf());

        await diary.Papers.ReadPdfAsync();

        Assert.Equal("/diary/papers/one.pdf", Opener.Opened);
        Assert.Equal("Edge", TextOf(diary.Reader!.Title));
        Assert.Null(diary.Papers.Problem);
        Assert.Null(Files.OpenedFile);
    }

    [Fact]
    public async Task SayWhereThePaperWasLeft()
    {
        var store = WithPdf();
        var diary = await ADiary(store);
        Assert.Null(diary.Papers.PlaceText);

        await diary.Papers.ReadPdfAsync();
        diary.Reader!.Place = new ReadingPlace(3);
        await diary.Reader.CloseAsync();

        Assert.Null(diary.Reader);
        Assert.Equal("You were on page 3", diary.Papers.PlaceText);
    }

    [Fact]
    public async Task OpenThePdfInTheSystemsProgram()
    {
        var diary = await ADiary(WithPdf());

        await diary.Papers.OpenPdfElsewhereAsync();

        Assert.Equal("/diary/papers/one.pdf", Files.OpenedFile);
        Assert.Null(diary.Papers.Problem);
        Assert.Null(diary.Reader);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SayWhichFileIsMissing(bool isReadHere)
    {
        var diary = await ADiary([], APaper("Edge", pdf: new PdfFile("one.pdf", "edge.pdf")));

        await (isReadHere ? diary.Papers.ReadPdfAsync() : diary.Papers.OpenPdfElsewhereAsync());

        Assert.Null(Files.OpenedFile);
        Assert.Null(diary.Reader);
        Assert.Contains("edge.pdf is missing", diary.Papers.Problem);
        Assert.Contains("one.pdf", diary.Papers.Problem);
    }

    [Fact]
    public async Task SayWhereThePdfIsWhenNothingOpensIt()
    {
        Files.CanOpenFiles = false;
        var diary = await ADiary(WithPdf());

        await diary.Papers.OpenPdfElsewhereAsync();

        Assert.Contains("/diary/papers/one.pdf", diary.Papers.Problem);
    }

    private static InMemoryEntryStore WithPdf()
    {
        var store = new InMemoryEntryStore([], papers: [APaper("Edge", pdf: new PdfFile("one.pdf", "edge.pdf"))]);
        store.PaperFiles.Kept.Add("one.pdf");
        return store;
    }

    // Deleting

    [Fact]
    public async Task DeleteAPaperAndKeepItsNameOnWhatWasWritten()
    {
        var paper = APaper("Edge transport in thin films", Edge);
        var entry = AnEntry("From it", From(paper, 3));
        var store = new InMemoryEntryStore([entry], papers: [paper, APaper("Next", daysAgo: 1)]);
        var diary = await ADiary(store);

        diary.Papers.AskToDelete();
        Assert.Empty(store.Calls);
        await diary.Papers.DeleteAsync();

        Assert.Equal([nameof(store.DeletePaperAsync)], store.Calls);
        Assert.Equal("Next", diary.Papers.SelectedRow?.Title);
        Assert.Null(entry.Source!.PaperId);
        Assert.Equal(paper.FullName, entry.Source.PaperName);
        Assert.Null(entry.ModifiedAt);
        Assert.Equal($"{paper.FullName}, p. 3", diary.SelectedSource?.Text);
        Assert.Null(diary.SelectedSource?.Paper);
    }

    [Fact]
    public async Task ForgetTheDeleteQuestionWhenAnotherPaperIsChosen()
    {
        var diary = await ADiary([], APaper("One"), APaper("Two", daysAgo: 1));
        diary.Papers.AskToDelete();

        diary.Papers.SelectedRow = diary.Papers.Rows[1];

        Assert.False(diary.Papers.IsConfirmingDelete);
        await Assert.ThrowsAsync<InvalidOperationException>(diary.Papers.DeleteAsync);
    }
}
