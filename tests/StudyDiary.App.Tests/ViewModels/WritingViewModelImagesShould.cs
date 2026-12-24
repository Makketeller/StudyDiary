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
        Assert.Null(writing.ImageProblem);
    }

    [Fact]
    public async Task AddTheOthersWhenOneIsNoImage()
    {
        var writing = await ANewEntry();

        var words = await writing.AddImagesAsync([Image("thesis.pdf", "no image"), Image("plot.png")]);

        Assert.Equal("![plot.png](000000000001.png)", words);
        Assert.StartsWith("thesis.pdf is not an image", writing.ImageProblem);
    }

    [Fact]
    public async Task SayWhyAnImageCouldNotBeKept()
    {
        var writing = await ANewEntry();
        _store.Attachments.Failure = new IOException("The disk is full.");

        Assert.Null(await writing.AddImagesAsync([Image("plot.png")]));

        Assert.Equal("plot.png couldn't be added. The disk is full.", writing.ImageProblem);
    }

    [Fact]
    public async Task ForgetAProblemOnceTheSheetIsClosed()
    {
        var writing = await ANewEntry();
        await writing.AddImagesAsync([Image("thesis.pdf", "no image")]);

        writing.Cancel();

        Assert.Null(writing.ImageProblem);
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

    private static NewImage Image(string label, string? content = null) => new(
        label,
        () => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(content ?? $"{label}'s pixels"))));

    private async Task<WritingViewModel> ANewEntry()
    {
        var clock = new ManualTimeProvider(new(2026, 12, 22, 9, 0, 0, TimeSpan.FromHours(1)));
        var diary = await DiaryViewModel.LoadAsync(
            _store, clock, new LeitnerScheduler(), LeitnerLadder.Default, new Random(1),
            new FakeDiaryKeeper(), _files, new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture());
        diary.StartNewEntry();
        return diary.Writing!;
    }
}
