// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.Tests.ViewModels;

public class PassageEntryViewModelShould : PaperTests
{
    private static readonly PageRect Figure = new(100, 100, 300, 250);

    private readonly Paper _paper = APaper("Edge transport in thin films", Edge, new PdfFile("one.pdf", "edge.pdf"));
    private readonly InMemoryEntryStore _store;

    public PassageEntryViewModelShould()
    {
        _store = new InMemoryEntryStore([], papers: [_paper]);
        _store.PaperFiles.Kept.Add("one.pdf");
    }

    private async Task<DiaryViewModel> AReadingDiary()
    {
        var diary = await ADiary(_store);
        await diary.Papers.ReadPdfAsync();
        return diary;
    }

    private static void PickText(DiaryViewModel diary, string words = "The current * lasts.", int page = 3)
    {
        var writer = new PageWriter().Line(words, 50, 100);
        diary.Reader!.PickText(page, writer.Read(), writer.Read().ParagraphAt(0));
    }

    [Fact]
    public async Task PutTheParagraphInTheEntryAfterTheOwnWords()
    {
        var diary = await AReadingDiary();
        PickText(diary);
        var writing = diary.Reader!.Writing;
        Assert.True(writing.UsesText);
        writing.Title = "Does it last?";
        writing.Body = "Yes, it does.\n";
        writing.Tags = "films";

        await writing.SaveAsync();

        var entry = Assert.Single(diary.Entries);
        Assert.Equal("Does it last?", entry.Title);
        Assert.Equal("Yes, it does.\n\n> The current \\* lasts.", entry.Body);
        Assert.Equal("films", Assert.Single(entry.Tags).Name);
        Assert.Equal(From(_paper, 3), entry.Source);
        Assert.Equal([nameof(_store.AddAsync)], _store.Calls);
        Assert.Equal("Saved. It comes back tomorrow.", diary.Reader.Saved);
        Assert.False(writing.HasPassage);
        Assert.Equal(("", "", ""), (writing.Title, writing.Body, writing.Tags));
        Assert.Empty(Opener.Document.CutOuts);
    }

    [Fact]
    public async Task NotPromiseThatAnEntryWithoutAQuestionComesBack()
    {
        var diary = await AReadingDiary();
        PickText(diary);

        await diary.Reader!.Writing.SaveAsync();

        Assert.False(Assert.Single(diary.Entries).HasQuestion);
        Assert.Equal("Saved. Without a question it isn't asked in review.", diary.Reader.Saved);
    }

    [Fact]
    public async Task PutAFigureInTheEntryAsAPicture()
    {
        var diary = await AReadingDiary();
        diary.Reader!.PickArea(2, Figure);
        var writing = diary.Reader.Writing;
        Assert.True(writing.UsesPicture);
        Assert.False(writing.CanUseText);
        Assert.Equal([2, 1], writing.Picture);
        writing.Title = "What does it show?";

        await writing.SaveAsync();

        Assert.Equal("![From Author 2024, p. 2](000000000001.png)", Assert.Single(diary.Entries).Body);
        Assert.Equal("\u0002\u0001", _store.Attachments.Kept["000000000001.png"]);
        Assert.Single(Opener.Document.CutOuts);
    }

    // The hidden parts are the question then.
    [Fact]
    public async Task SaveAFigureWithPartsHiddenWithoutAnyWords()
    {
        var diary = await AReadingDiary();
        diary.Reader!.PickArea(2, Figure);
        var writing = diary.Reader.Writing;
        Assert.False(writing.CanSave);

        writing.StartHidingInPicture();
        writing.Hiding!.Press(10, 10, reachX: 1, reachY: 1);
        writing.Hiding.DragTo(30, 20);
        writing.Hiding.Release();
        writing.Hiding.Done();
        Assert.True(writing.CanSave);
        writing.LeaveOut();
        Assert.False(writing.CanSave);
        writing.UsePicture();

        await writing.SaveAsync();

        var entry = Assert.Single(diary.Entries);
        Assert.Equal("![From Author 2024, p. 2](000000000001.png \"hidden: 10 10 20 10\")", entry.Title);
        Assert.Equal("", entry.Body);
        Assert.Empty(writing.Hidden);
    }

    [Fact]
    public async Task ForgetTheHiddenPartsWithTheirFigure()
    {
        var diary = await AReadingDiary();
        diary.Reader!.PickArea(2, Figure);
        var writing = diary.Reader.Writing;
        writing.StartHidingInPicture();
        writing.Hiding!.Press(10, 10, reachX: 1, reachY: 1);
        writing.Hiding.DragTo(30, 20);
        writing.Hiding.Release();
        writing.Hiding.Done();

        diary.Reader.PickArea(3, Figure);

        Assert.Empty(writing.Hidden);
        Assert.False(writing.CanSave);
    }

    [Fact]
    public async Task KeepOnlyTheLinkWhenThePassageIsLeftOut()
    {
        var diary = await AReadingDiary();
        PickText(diary);
        var writing = diary.Reader!.Writing;
        writing.Title = "Does it last?";
        writing.Body = "Yes.";
        writing.LeaveOut();

        await writing.SaveAsync();

        var entry = Assert.Single(diary.Entries);
        Assert.Equal("Yes.", entry.Body);
        Assert.Equal(From(_paper, 3), entry.Source);
    }

    [Fact]
    public async Task KeepAParagraphAsAPictureWhenAskedTo()
    {
        var diary = await AReadingDiary();
        PickText(diary);
        var writing = diary.Reader!.Writing;
        writing.Title = "Why?";

        writing.UsePicture();
        writing.UseText();
        writing.UsePicture();
        await writing.SaveAsync();

        Assert.StartsWith("![From", Assert.Single(diary.Entries).Body, StringComparison.Ordinal);
        Assert.Single(Opener.Document.CutOuts); // made once, however often it is looked at
    }

    [Fact]
    public async Task NeedAQuestionOrOwnWords()
    {
        var diary = await AReadingDiary();
        PickText(diary);
        var writing = diary.Reader!.Writing;

        Assert.False(writing.CanSave);
        writing.Body = "It lasts.";
        Assert.True(writing.CanSave);
    }

    [Fact]
    public async Task KeepTheWordsWhenABetterPassageIsPicked()
    {
        var diary = await AReadingDiary();
        PickText(diary, page: 3);
        var writing = diary.Reader!.Writing;
        writing.Title = "Why?";

        PickText(diary, "Another one.", page: 4);

        Assert.Equal(("Why?", "Another one."), (writing.Title, writing.Passage!.Text));
        Assert.Equal("Author 2024, p. 4", writing.SourceText);
    }

    [Fact]
    public async Task KeepTheWordsWhenThePassageIsLetGoOf()
    {
        var diary = await AReadingDiary();
        PickText(diary);
        var writing = diary.Reader!.Writing;
        writing.Title = "Why?";

        writing.Cancel();

        Assert.False(writing.HasPassage);
        Assert.Equal("Why?", writing.Title);
        Assert.Empty(diary.Entries);
    }

    [Fact]
    public async Task NotShowThePictureOfThePassageBefore()
    {
        var diary = await AReadingDiary();
        var isReady = new TaskCompletionSource();
        Opener.Document.Delay = isReady.Task;
        diary.Reader!.PickArea(1, Figure);
        PickText(diary);

        isReady.SetResult();
        await Task.Yield();

        Assert.Null(diary.Reader.Writing.Picture);
    }

    [Fact]
    public async Task AddOneEntryHoweverOftenSaveIsPressed()
    {
        var diary = await AReadingDiary();
        var isReady = new TaskCompletionSource();
        Opener.Document.Delay = isReady.Task;
        diary.Reader!.PickArea(1, Figure);
        diary.Reader.Writing.Title = "Why?";

        var saves = new[] { diary.Reader.Writing.SaveAsync(), diary.Reader.Writing.SaveAsync() };
        isReady.SetResult();
        await Task.WhenAll(saves);

        Assert.Single(diary.Entries);
    }

    [Fact]
    public async Task StayWhenThePictureCannotBeKept()
    {
        var diary = await AReadingDiary();
        _store.Attachments.Failure = new IOException("The disk is full.");
        diary.Reader!.PickArea(1, Figure);
        var writing = diary.Reader.Writing;
        writing.Title = "Why?";

        await writing.SaveAsync();

        Assert.Empty(diary.Entries);
        Assert.True(writing.HasPassage);
        Assert.Contains("The disk is full.", writing.ImageProblem);
        Assert.Equal("Why?", writing.Title);
    }

    // A closed paper's picture is never made, and that is no failure.
    [Fact]
    public async Task DoNothingMoreForAPaperThatIsClosed()
    {
        var diary = await AReadingDiary();
        Opener.Document.Delay = Task.FromCanceled(new CancellationToken(canceled: true));
        diary.Reader!.PickArea(1, Figure);

        Assert.Null(await diary.Reader.Writing.MakePictureAsync());
        Assert.Null(diary.Reader.Writing.Picture);
    }
}
