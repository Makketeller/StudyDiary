// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text;
using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>Adding images to an entry while it is written.</summary>
public class WritingViewModelImagesShould
{
    private readonly InMemoryEntryStore _store = new([]);
    private readonly FakeScreenshots _screenshots = new();
    private readonly FakeFilePicker _files = new();

    [Fact]
    public async Task KeepTheChosenImagesAndSayWhatToWrite()
    {
        _files.Images.AddRange([Image("one.png"), Image("two.png")]);

        var words = await (await ANewEntry()).ChooseImagesAsync();

        Assert.Equal("![one.png](000000000001.png)\n![two.png](000000000002.png)", words);
        Assert.Equal(["one.png's pixels", "two.png's pixels"], _store.Attachments.Kept.Values);
    }

    [Fact]
    public async Task WriteNothingWhenNoneIsChosen()
    {
        var writing = await ANewEntry();

        Assert.Null(await writing.ChooseImagesAsync());
        Assert.Null(writing.Problem);
    }

    [Fact]
    public async Task AddTheOthersWhenOneIsNoImage()
    {
        var writing = await ANewEntry();

        var words = await writing.AddImagesAsync([Image("thesis.pdf", "no image"), Image("plot.png")]);

        Assert.Equal("![plot.png](000000000001.png)", words);
        Assert.StartsWith("thesis.pdf is not an image", writing.Problem);
    }

    [Fact]
    public async Task SayWhyAnImageCouldNotBeKept()
    {
        var writing = await ANewEntry();
        _store.Attachments.Failure = new IOException("The disk is full.");

        Assert.Null(await writing.AddImagesAsync([Image("plot.png")]));

        Assert.Equal("plot.png couldn't be added. The disk is full.", writing.Problem);
    }

    [Fact]
    public async Task ForgetAProblemOnceTheSheetIsClosed()
    {
        var writing = await ANewEntry();
        await writing.AddImagesAsync([Image("thesis.pdf", "no image")]);

        writing.Cancel();

        Assert.Null(writing.Problem);
    }

    // Otherwise the entry could be saved without the line that names it.
    [Fact]
    public async Task NotOfferToSaveWhileAnImageIsOnItsWay()
    {
        var writing = await ANewEntry();
        writing.Title = "Q";
        var reading = new TaskCompletionSource<Stream>();

        var adding = writing.AddImagesAsync([new NewImage("plot.png", () => reading.Task)]);
        Assert.False(writing.CanSave);

        reading.SetResult(new MemoryStream());
        await adding;
        Assert.True(writing.CanSave);
    }

    // A file belongs to one entry only (DESIGN §7).
    [Fact]
    public async Task GivePastedTextImagesOfItsOwn()
    {
        var writing = await ANewEntry();
        var copied = await writing.AddImagesAsync([Image("plot.png")]);

        var pasted = await writing.WithOwnImagesAsync($"See {copied} and ![gone](ffffffffffff.png)");

        Assert.Equal("See ![plot.png](000000000002.png) and ![gone](ffffffffffff.png)", pasted);
        Assert.Equal(["plot.png's pixels", "plot.png's pixels"], _store.Attachments.Kept.Values);
    }

    // Hiding parts of a figure

    [Theory]
    [InlineData("Question\n\n![p](a3f2c9d1b07e.png)", "Words")]
    [InlineData("Question", "Words\n\n![p](a3f2c9d1b07e.png)")]
    public async Task PutAFigureWithPartsHiddenInTheQuestion(string title, string body)
    {
        var writing = await ANewEntry();
        (writing.Title, writing.Body) = (title, body);

        writing.StartHiding(new ImagePart("a3f2c9d1b07e.png", "p"));
        HideAPart(writing);
        writing.Hiding!.Done();

        Assert.Null(writing.Hiding);
        Assert.Equal("Question\n\n![p](a3f2c9d1b07e.png \"hidden: 10 10 20 10\")", writing.Title);
        Assert.Equal("Words", writing.Body);
    }

    [Fact]
    public async Task LeaveAFigureWhereItIsWhenNothingIsHiddenAnyMore()
    {
        var writing = await ANewEntry();
        writing.Body = "![p](a3f2c9d1b07e.png \"hidden: 10 10 20 10\")";

        writing.StartHiding(new ImagePart("a3f2c9d1b07e.png", "p") { Hidden = [new(10, 10, 20, 10)] });
        writing.Hiding!.Press(15, 15, reachX: 1, reachY: 1);
        writing.Hiding.Release();
        writing.Hiding.DeleteSelected();
        writing.Hiding.Done();

        Assert.Equal("", writing.Title);
        Assert.Equal("![p](a3f2c9d1b07e.png)", writing.Body);
    }

    [Fact]
    public async Task ChangeNoWordWhenHidingIsCancelledOrChangedNothing()
    {
        var writing = await ANewEntry();
        const string Body = "![p](a3f2c9d1b07e.png \"A caption\")";
        writing.Body = Body;

        writing.StartHiding(new ImagePart("a3f2c9d1b07e.png", "p"));
        HideAPart(writing);
        writing.Hiding!.Cancel();
        Assert.Null(writing.Hiding);
        Assert.Equal(Body, writing.Body);

        writing.StartHiding(new ImagePart("a3f2c9d1b07e.png", "p"));
        writing.Hiding!.Done();
        Assert.Equal(Body, writing.Body);
    }

    // A post is never reviewed.
    [Fact]
    public async Task OfferToHidePartsInAnEntryOnly()
    {
        var diary = await ADiary();
        diary.StartNewEntry();
        Assert.True(diary.Writing!.CanHideParts);
        diary.Writing.Cancel();

        diary.DailyLog.Write();

        Assert.False(diary.DailyLog.Writing!.CanHideParts);
    }

    [Fact]
    public async Task WriteAScreenshotWhereTheCursorIs()
    {
        _screenshots.Next = Image("Screenshot");
        var writing = await ANewEntry();
        Assert.True(writing.CanTakeScreenshot);

        var words = await writing.TakeScreenshotAsync();

        Assert.StartsWith("![Screenshot](", words);
        Assert.Null(writing.Problem);
    }

    [Fact]
    public async Task WriteNothingWhenNoScreenshotWasTakenAfterAll()
    {
        var writing = await ANewEntry();

        Assert.Null(await writing.TakeScreenshotAsync());
        Assert.Null(writing.Problem);
    }

    [Fact]
    public async Task SayWhatToDoWhereNoScreenshotCanBeTaken()
    {
        _screenshots.Failure = new IOException("There is no portal.");
        var writing = await ANewEntry();

        Assert.Null(await writing.TakeScreenshotAsync());

        Assert.Contains("paste it with Ctrl+V", writing.Problem);
    }

    [Fact]
    public async Task TakeScreenshotsForThePostsAndTheEditsToo()
    {
        var diary = await ADiary();
        diary.DailyLog.Write();
        diary.DailyLog.WriteOnTheSheet();
        Assert.True(diary.Writing!.CanTakeScreenshot);
        diary.Writing.Cancel();

        diary.StartNewEntry();
        diary.Writing!.Title = "Q";
        await diary.Writing.SaveAsync();
        diary.StartEdit();

        Assert.True(diary.Writing!.CanTakeScreenshot);
    }

    private static void HideAPart(WritingViewModel writing)
    {
        writing.Hiding!.Press(10, 10, reachX: 1, reachY: 1);
        writing.Hiding.DragTo(30, 20);
        writing.Hiding.Release();
    }

    private static NewImage Image(string label, string? content = null) => new(
        label,
        () => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(content ?? $"{label}'s pixels"))));

    private async Task<WritingViewModel> ANewEntry()
    {
        var diary = await ADiary();
        diary.StartNewEntry();
        return diary.Writing!;
    }

    private Task<DiaryViewModel> ADiary()
    {
        var clock = new ManualTimeProvider(new(2026, 12, 22, 9, 0, 0, TimeSpan.FromHours(1)));
        return DiaryViewModel.LoadAsync(
            _store, clock, new LeitnerScheduler(), LeitnerLadder.Default, new Random(1),
            new FakeDiaryKeeper(), _files, new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper(),
            screenshots: _screenshots);
    }
}
