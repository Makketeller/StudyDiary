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

public class ReaderViewModelShould : PaperTests
{
    private readonly Paper _paper = APaper("Edge transport in thin films", Edge, new PdfFile("one.pdf", "edge.pdf"));

    private FakePdfDocument Document => Opener.Document;

    private async Task<DiaryViewModel> AReadingDiary(params Entry[] entries)
    {
        var store = new InMemoryEntryStore(entries, papers: [_paper]);
        store.PaperFiles.Kept.Add("one.pdf");
        var diary = await ADiary(store);
        await diary.Papers.ReadPdfAsync();
        return diary;
    }

    private async Task<ReaderViewModel> AReader(params Entry[] entries) => (await AReadingDiary(entries)).Reader!;

    // Opening

    [Fact]
    public async Task OpenAPaperAtItsStart()
    {
        var reader = await AReader();

        Assert.Same(Document, reader.Document);
        Assert.Equal(("1", "of 5"), (reader.TypedPage, reader.PageCountText));
        Assert.Equal("Edge transport in thin films", TextOf(reader.Title));
        Assert.True(reader.FitsWidth);
        Assert.False(reader.IsOpening);
        Assert.Null(reader.Problem);
    }

    [Fact]
    public async Task SayWhyAPaperCannotBeRead()
    {
        Opener.Refusal = "It is damaged, or no PDF.";

        var reader = await AReader();

        Assert.Equal("This PDF can't be read here. It is damaged, or no PDF.", reader.Problem);
        Assert.Null(reader.Document);
        Assert.False(reader.IsOpening);
    }

    [Fact]
    public async Task OfferTheSystemsProgramForWhatItCannotRead()
    {
        Opener.Refusal = "No.";
        var reader = await AReader();

        await reader.OpenElsewhereAsync();
        Assert.Equal("/diary/papers/one.pdf", Files.OpenedFile);

        Files.CanOpenFiles = false;
        await reader.OpenElsewhereAsync();
        Assert.Contains("couldn't be opened", reader.Problem);
    }

    [Fact]
    public async Task LetGoOfAPaperThatOpensAfterItWasClosed()
    {
        var opens = new TaskCompletionSource();
        Opener.Delay = opens.Task;
        var store = new InMemoryEntryStore([], papers: [_paper]);
        store.PaperFiles.Kept.Add("one.pdf");
        var diary = await ADiary(store);
        var reading = diary.Papers.ReadPdfAsync();
        var reader = diary.Reader!;
        Assert.True(reader.IsOpening);

        await reader.CloseAsync();
        opens.SetResult();
        await reading;

        Assert.Null(diary.Reader);
        Assert.Null(reader.Document);
        Assert.True(Document.IsDisposed);
        Assert.Empty(Opener.Places);
    }

    // The place

    [Fact]
    public async Task ReopenWhereItWasLeft()
    {
        var place = new ReadingPlace(5, 0.25, 1.5);
        var reader = await AReader();
        reader.Place = place;
        await reader.CloseAsync();
        Assert.True(Document.IsDisposed);

        Assert.Equal(place, (await AReader()).Place);
    }

    [Fact]
    public async Task OpenAtTheLastPageOfAPdfThatGotShorter()
    {
        Opener.Places[_paper.Id] = new ReadingPlace(40);

        Assert.Equal(5, (await AReader()).Page);
    }

    [Fact]
    public async Task NotLoseThePlaceToALookAtASource()
    {
        var left = new ReadingPlace(5, 0.25, 1.5);
        Opener.Places[_paper.Id] = left;
        var diary = await AReadingDiary(AnEntry("Why?", From(_paper, 2)));
        await diary.Reader!.CloseAsync();
        diary.ShowWholeDiary();

        await diary.OpenSourceAsync();
        Assert.Equal(new ReadingPlace(2, Zoom: 1.5), diary.Reader!.Place);
        diary.Reader.Place = new ReadingPlace(2, 0.4, 1.5);
        await diary.Reader.CloseAsync();
        Assert.Equal(left, Opener.Places[_paper.Id]);

        // From another page on, it is reading.
        await diary.OpenSourceAsync();
        diary.Reader!.Place = new ReadingPlace(3);
        await diary.Reader.CloseAsync();
        Assert.Equal(new ReadingPlace(3), Opener.Places[_paper.Id]);
    }

    [Fact]
    public async Task GoOnlyToPagesThereAre()
    {
        var reader = await AReader();
        var shown = new List<int>();
        reader.Shown += (page, _) => shown.Add(page);

        reader.GoToPage(3);
        reader.GoToPage(0);
        reader.GoToPage(99);

        Assert.Equal([3, 1, 5], shown);
    }

    [Fact]
    public async Task GoToThePageThatIsTyped()
    {
        var reader = await AReader();
        var shown = new List<int>();
        reader.Shown += (page, _) =>
        {
            shown.Add(page);
            reader.Place = new ReadingPlace(page);
        };

        reader.TypedPage = "4";
        reader.GoToTypedPage();
        Assert.Equal([4], shown);
        Assert.Equal("Back to page 1", reader.GoBackText);

        reader.TypedPage = "four";
        reader.GoToTypedPage();
        reader.GoToTypedPage();
        Assert.Equal([4], shown);
        Assert.Equal("4", reader.TypedPage);
    }

    // A password

    [Fact]
    public async Task AskForThePasswordOfALockedPaper()
    {
        Opener.Password = "sesame";
        var reader = await AReader();
        Assert.True(reader.IsLocked);
        Assert.Null(reader.PasswordProblem);

        reader.Password = "wrong";
        await reader.UnlockAsync();
        Assert.True(reader.IsLocked);
        Assert.Equal(("That isn't its password.", ""), (reader.PasswordProblem, reader.Password));

        reader.Password = "sesame";
        await reader.UnlockAsync();
        Assert.False(reader.IsLocked);
        Assert.Same(Document, reader.Document);
        Assert.Equal("", reader.Password);
    }

    // Links and the table of contents

    [Fact]
    public async Task FollowALinkAndComeBack()
    {
        var reader = await AReader();
        var jumps = new List<ReadingPlace>();
        reader.Jumped += (place, _) =>
        {
            jumps.Add(place);
            reader.Place = place;
        };
        var from = new ReadingPlace(2, 0.5, 1.5);
        reader.Place = from;
        Assert.False(reader.CanGoBack);

        // Halfway down, less the room above it.
        await reader.GoToAsync(new PdfPlace(4, 50, 400));
        Assert.Equal(new ReadingPlace(4, 388 / 800.0, 1.5), jumps[^1]);
        await reader.GoToAsync(new PdfPlace(5));
        Assert.Equal(new ReadingPlace(5, 0, 1.5), jumps[^1]);

        Assert.Equal("Back to page 4", reader.GoBackText);
        reader.GoBack();
        reader.GoBack();
        Assert.Equal(from, reader.Place);
        Assert.False(reader.CanGoBack);
        reader.GoBack();
        Assert.Equal(4, jumps.Count);
    }

    [Fact]
    public async Task FollowNoLinkToAPageThatIsNotThere()
    {
        var reader = await AReader();

        await reader.GoToAsync(new PdfPlace(6));

        Assert.False(reader.CanGoBack);
    }

    [Fact]
    public async Task OfferATableOfContentsOnlyWhenThePaperHasOne()
    {
        var reader = await AReader();
        Assert.Null(reader.Outline);
        reader.ToggleOutline();
        Assert.False(reader.ShowsOutline);
        await reader.CloseAsync();

        Document.Outline = [new("Methods", 0, new PdfPlace(3))];
        reader = await AReader();
        reader.ToggleOutline();
        Assert.True(reader.ShowsOutline);
        reader.Place = new ReadingPlace(3);
        Assert.True(Assert.Single(reader.Outline!.Rows).IsHere);
    }

    // Zoom

    [Fact]
    public async Task ZoomInStepsFromWhateverIsShown()
    {
        var reader = await AReader();
        reader.ShownZoom = 0.97; // as the view fits the width

        reader.ZoomIn();
        Assert.Equal(1, reader.Place.Zoom);
        reader.ShownZoom = 1;
        reader.ZoomOut();
        Assert.Equal(0.9, reader.Place.Zoom);
        Assert.Equal("100%", reader.ZoomText);

        reader.FitWidth();
        Assert.True(reader.FitsWidth);
    }

    [Fact]
    public async Task StopAtTheLargestAndSmallestZoom()
    {
        var reader = await AReader();
        reader.ShownZoom = 5;
        reader.ZoomIn();
        Assert.Equal(5, reader.Place.Zoom);

        reader.Zoom(0.001);
        Assert.Equal(0.25, reader.Place.Zoom);
        reader.ShownZoom = 0.25;
        reader.ZoomOut();
        Assert.Equal(0.25, reader.Place.Zoom);
    }

    // Finding

    [Fact]
    public async Task FindWordsFromThePageBeingRead()
    {
        Document.Texts[1] = new PageWriter().Line("an edge", 50, 100).Read();
        Document.Texts[3] = new PageWriter().Line("Edge and edge", 50, 100).Read();
        var reader = await AReader();
        reader.Place = new ReadingPlace(2);
        var shown = new List<int>();
        reader.Shown += (page, _) => shown.Add(page);
        reader.StartFinding();

        reader.Words = "edge";
        await reader.LookAsync();

        Assert.Equal("2 of 3", reader.FoundText);
        Assert.Equal(3, reader.Current?.Page);

        shown.Clear();
        reader.FindNext();
        reader.FindNext();
        Assert.Equal("1 of 3", reader.FoundText);
        reader.FindPrevious();
        Assert.Equal("3 of 3", reader.FoundText);
        Assert.Equal([3, 1, 3], shown);
    }

    [Fact]
    public async Task GoBackToTheStartWhenTheWordsAreOnlyBefore()
    {
        Document.Texts[1] = new PageWriter().Line("an edge", 50, 100).Read();
        var reader = await AReader();
        reader.Place = new ReadingPlace(4);

        reader.Words = "edge";
        await reader.LookAsync();

        Assert.Equal("1 of 1", reader.FoundText);
    }

    [Fact]
    public async Task SayWhenItFindsNothing()
    {
        var reader = await AReader();

        reader.Words = "nowhere";
        await reader.LookAsync();
        Assert.Equal("Not found", reader.FoundText);
        reader.FindNext();
        Assert.Null(reader.Current);

        reader.Words = " ";
        Assert.Equal("", reader.FoundText);
    }

    [Fact]
    public async Task KeepTheWordsAndNoMarksOnceFindingEnds()
    {
        Document.Texts[1] = new PageWriter().Line("an edge", 50, 100).Read();
        var reader = await AReader();
        reader.StartFinding();
        reader.Words = "edge";
        await reader.LookAsync();

        reader.StopFinding();

        Assert.False(reader.IsFinding);
        Assert.False(reader.HasFound);
        Assert.Equal("edge", reader.Words);
    }

    // Picking

    [Fact]
    public async Task PickTheParagraphThatIsClicked()
    {
        var page = new PageWriter().Lines(50, 100, "The edge of a film carries a cur¬", "rent that lasts.");
        var reader = await AReader();

        await reader.PickAroundAsync(2, page.Read(), page.IndexOf("lasts"));

        var passage = reader.Writing.Passage!;
        Assert.Equal((2, "The edge of a film carries a current that lasts."), (passage.Page, passage.Text));
        Assert.Equal(2, passage.Marks.Length);
        Assert.Equal("Author 2024, p. 2", reader.Writing.SourceText);
        Assert.Equal([new PagePart(2, new PageRect(46, 96, 219, 126))], passage.Areas);
    }

    [Fact]
    public async Task FollowAParagraphToTheNextPage()
    {
        var first = new PageWriter().Lines(50, 700, "The edge of a film carries a current", "that the middle of it does not carry");
        Document.Texts[2] = first.Read();
        Document.Texts[3] = new PageWriter().Lines(50, 50, "at all, as was seen in many films and", "at every field.").Read();
        var reader = await AReader();

        await reader.PickAroundAsync(2, Document.Texts[2], first.IndexOf("edge"));

        var passage = reader.Writing.Passage!;
        Assert.Equal(
            "The edge of a film carries a current that the middle of it does not carry at all, as was seen in many "
            + "films and at every field.", passage.Text);
        Assert.Equal(2, passage.Page);
        Assert.Equal([2, 2, 3, 3], passage.Marks.Select(mark => mark.Page));
        reader.Writing.UsePicture();
        Assert.Equal([2, 3], Assert.Single(Document.CutOuts).Select(part => part.Page));
    }

    [Fact]
    public async Task PickAWholeFormulaAsAPicture()
    {
        var page = new PageWriter()
            .Line("The conductance of the film is", 50, 100)
            .Line("G = 2e", 150, 130, isMath: true)
            .Line("h", 170, 142, isMath: true);
        var reader = await AReader();

        await reader.PickAroundAsync(1, page.Read(), page.IndexOf("G"));

        Assert.Null(reader.Writing.Passage!.Text);
        Assert.Equal(new PageRect(146, 126, 184, 156), Assert.Single(reader.Writing.Passage.Areas).Area);
    }

    [Fact]
    public async Task PickAnAreaAsAPictureOnThePage()
    {
        var reader = await AReader();

        reader.PickArea(1, new PageRect(500, 700, 900, 900));

        Assert.Null(reader.Writing.Passage!.Text);
        Assert.Equal([new PagePart(1, new PageRect(500, 700, 600, 800))], reader.Writing.Passage.Areas);
        Assert.Equal([new PagePart(1, new PageRect(500, 700, 600, 800))], Assert.Single(Document.CutOuts));
    }

    [Fact]
    public async Task TakeASlipOfTheHandForNothing()
    {
        var reader = await AReader();

        reader.PickArea(1, new PageRect(100, 100, 103, 300));

        Assert.False(reader.Writing.HasPassage);
    }

    [Fact]
    public async Task ExplainAClickThatFindsNoTextOnlyOnAScannedPage()
    {
        var reader = await AReader();

        reader.ClickBesideText(new PageWriter().Line("Text", 50, 100).Read());
        Assert.Null(reader.Hint);

        reader.ClickBesideText(PageText.Empty);
        Assert.Contains("Drag a box", reader.Hint);

        reader.PickArea(1, new PageRect(100, 100, 200, 200));
        Assert.Null(reader.Hint);
    }

    // What was written

    [Fact]
    public async Task ListWhatWasWrittenFromThePage()
    {
        var other = APaper("Other");
        var reader = await AReader(
            AnEntry("One", From(_paper, 2)), AnEntry("Two", From(_paper, 3)), AnEntry("Three", From(_paper)),
            AnEntry("Four", From(other, 2)));
        Assert.False(reader.HasEntries);

        reader.Place = new ReadingPlace(2);

        Assert.Equal("One", TextOf(Assert.Single(reader.EntriesFromThisPage).Headline));
    }

    [Fact]
    public async Task LeaveThePaperForAnEntry()
    {
        var entry = AnEntry("One", From(_paper, 1));
        var diary = await AReadingDiary(entry);

        diary.Reader!.EntriesFromThisPage.Single().Open();

        Assert.Null(diary.Reader);
        Assert.True(diary.ShowsEntries);
        Assert.Same(entry, diary.SelectedEntry);
        Assert.True(Document.IsDisposed);
    }

    [Fact]
    public async Task KeepWordsBegunBesideAPaperUntilItIsOpenAgain()
    {
        var diary = await AReadingDiary();
        diary.Reader!.PickArea(1, new PageRect(100, 100, 200, 200));
        diary.Reader.Writing.Title = "Half a quest";
        await diary.Reader.CloseAsync();

        await diary.Papers.ReadPdfAsync();

        Assert.False(diary.Reader!.Writing.HasPassage);
        Assert.Equal("Half a quest", diary.Reader.Writing.Title);
    }
}
