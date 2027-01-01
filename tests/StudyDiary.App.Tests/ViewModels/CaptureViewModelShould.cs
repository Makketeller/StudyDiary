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

namespace StudyDiary.App.Tests.ViewModels;

public class CaptureViewModelShould
{
    // 00:30 at +02:00: still the 8th in UTC, so a day taken from UTC is wrong.
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));

    private readonly FakeCaptures _captures = new();
    private readonly FakeScreenshots _screenshots = new();
    private readonly ManualTimeProvider _clock = new(Now);
    private int _timesClosed;

    private CaptureViewModel ACapture(UnfinishedCapture? unfinished = null) => new(
        _captures, new FakeFilePicker(), _screenshots, new FakeCaptureShortcut(), _clock, unfinished ?? UnfinishedCapture.None,
        closed: () => _timesClosed++);

    [Fact]
    public async Task KeepTheThoughtAndCloseTheWindow()
    {
        var capture = ACapture();
        capture.Entry.Body = "The gap closes at 12 K?";

        await capture.SaveAsync();

        var kept = Assert.Single(_captures.Kept);
        Assert.Equal("The gap closes at 12 K?", kept.Body);
        Assert.Equal(new DateOnly(2026, 10, 9), kept.CreatedOn);
        Assert.Equal(Now, kept.CreatedAt);
        Assert.Equal(1, _timesClosed);
        Assert.True(capture.CanClose);
    }

    [Fact]
    public async Task DoNothingWhenAskedToSaveAnEmptyThought()
    {
        await ACapture().SaveAsync();

        Assert.Empty(_captures.Kept);
        Assert.Equal(0, _timesClosed);
    }

    [Fact]
    public async Task KeepAThoughtOnceWhenSavedTwiceInARow()
    {
        var disk = new TaskCompletionSource();
        _captures.Wait = disk.Task;
        var capture = ACapture();
        capture.Entry.Body = "A thought";

        var first = capture.SaveAsync();
        var second = capture.SaveAsync();
        Assert.False(capture.CanClose);
        disk.SetResult();
        await Task.WhenAll(first, second);

        Assert.Single(_captures.Kept);
        Assert.Equal(1, _timesClosed);
    }

    [Fact]
    public async Task HoldOnToTheWordsWhenTheyCannotBeSaved()
    {
        _captures.Failure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.Entry.Body = "A thought";

        await capture.SaveAsync();

        Assert.Equal("A thought", capture.Entry.Body);
        Assert.Equal("This couldn't be saved. The disk is full.", capture.Problem);
        Assert.Equal(0, _timesClosed);
    }

    [Fact]
    public async Task ForgetTheProblemOnceSavingWorks()
    {
        _captures.Failure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.Entry.Body = "A thought";
        await capture.SaveAsync();

        _captures.Failure = null;
        await capture.SaveAsync();

        Assert.Null(capture.Problem);
        Assert.Single(_captures.Kept);
    }

    [Fact]
    public async Task CloseAtOnceWhenNothingIsWritten()
    {
        var capture = ACapture();

        Assert.True(capture.CanClose);
        await capture.CancelAsync();

        Assert.Equal(1, _timesClosed);
        Assert.Equal(UnfinishedCapture.None, _captures.Unfinished);
    }

    [Fact]
    public async Task KeepCancelledWordsForTheNextTime()
    {
        var capture = ACapture();
        capture.Entry.Body = "Half a thou";

        Assert.False(capture.CanClose);
        await capture.CancelAsync();

        Assert.Equal(UnfinishedCapture.None with { Body = "Half a thou" }, _captures.Unfinished);
        Assert.Empty(_captures.Kept);
        Assert.Equal(1, _timesClosed);
        Assert.True(capture.CanClose);
    }

    [Fact]
    public void BeginWithTheWordsOfTheLastTime()
    {
        var capture = ACapture(UnfinishedCapture.None with { Body = "Half a thou" });

        Assert.Equal("Half a thou", capture.Entry.Body);
        Assert.True(capture.Entry.CanSave);
    }

    [Fact]
    public async Task CloseTheSecondTimeWhenTheWordsCannotBeKept()
    {
        _captures.Failure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.Entry.Body = "Half a thou";

        await capture.CancelAsync();
        Assert.Equal(0, _timesClosed);
        Assert.EndsWith("Closing again lets them go. The disk is full.", capture.Problem);

        await capture.CancelAsync();
        Assert.Equal(1, _timesClosed);
    }

    [Fact]
    public async Task GuardWordsWrittenAfterTheyCouldNotBeKept()
    {
        _captures.Failure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.Entry.Body = "Half a thou";
        await capture.CancelAsync();

        capture.Entry.Body = "Half a thought";

        Assert.False(capture.CanClose);
    }

    [Fact]
    public async Task ShowAScreenshotBesideTheWordsAndKeepItAfterThem()
    {
        _screenshots.Next = AScreenshot();
        var capture = ACapture();
        capture.Entry.Body = "The gap closes here";

        await capture.AddScreenshotAsync();

        Assert.Equal("The gap closes here", capture.Entry.Body);
        Assert.True(capture.Entry.HasPictures);
        var reference = Assert.Single(capture.Entry.Pictures).Reference;
        Assert.StartsWith("![Screenshot](", reference);

        await capture.SaveAsync();
        Assert.Equal($"The gap closes here\n\n{reference}", Assert.Single(_captures.Kept).Body);
    }

    [Fact]
    public async Task SaveAPictureWithoutWords()
    {
        var capture = ACapture();
        Assert.False(capture.Entry.CanSave);

        // As it is pasted, too: the text box is given nothing to write.
        Assert.Null(await capture.Entry.AddImagesAsync([AScreenshot()]));
        Assert.True(capture.Entry.CanSave);
        Assert.False(capture.CanClose);
        var reference = capture.Entry.Pictures[0].Reference;
        await capture.SaveAsync();

        Assert.Equal(reference, Assert.Single(_captures.Kept).Body);
    }

    [Fact]
    public async Task LetAPictureBeRemoved()
    {
        var capture = ACapture();
        await capture.Entry.AddImagesAsync([AScreenshot()]);
        await capture.Entry.AddImagesAsync([AScreenshot()]);
        var second = capture.Entry.Pictures[1];

        capture.Entry.Pictures[0].Remove();
        Assert.Equal([second], capture.Entry.Pictures);

        second.Remove();
        Assert.False(capture.Entry.HasPictures);
        Assert.False(capture.Entry.CanSave);
    }

    [Fact]
    public async Task HaveItsPicturesTheNextTimeToo()
    {
        var first = ACapture();
        first.Entry.Body = "Half a thou";
        await first.Entry.AddImagesAsync([AScreenshot()]);
        var reference = first.Entry.Pictures[0].Reference;
        await first.CancelAsync();

        var next = ACapture(_captures.Unfinished);

        Assert.Equal("Half a thou", next.Entry.Body);
        Assert.Equal(reference, Assert.Single(next.Entry.Pictures).Reference);
    }

    [Fact]
    public async Task AddNothingWhenNoScreenshotWasTakenAfterAll()
    {
        var capture = ACapture();

        await capture.AddScreenshotAsync();

        Assert.False(capture.Entry.HasPictures);
        Assert.Null(capture.Entry.Problem);
    }

    [Fact]
    public async Task SayWhatToDoWhereNoScreenshotCanBeTaken()
    {
        _screenshots.Failure = new IOException("There is no portal.");
        var capture = ACapture();

        await capture.AddScreenshotAsync();
        Assert.Contains("paste it with Ctrl+V", capture.Entry.Problem);

        _screenshots.Failure = null;
        await capture.AddScreenshotAsync();
        Assert.Null(capture.Entry.Problem);
    }

    [Fact]
    public async Task TakeOneScreenshotAtATime()
    {
        var user = new TaskCompletionSource();
        _screenshots.Wait = user.Task;
        _screenshots.Next = AScreenshot();
        var capture = ACapture();

        var first = capture.AddScreenshotAsync();
        await capture.AddScreenshotAsync();
        user.SetResult();
        await first;

        Assert.Single(capture.Entry.Pictures);
        Assert.Equal(1, _screenshots.TimesTaken);
    }

    [Fact]
    public void ShowItsKeysAndGoBackToTheThought()
    {
        var capture = ACapture();
        capture.Entry.Body = "Half a thou";

        capture.ShowShortcut();
        Assert.True(capture.ShowsShortcut);

        capture.Shortcut.Close();
        Assert.False(capture.ShowsShortcut);
        Assert.Equal("Half a thou", capture.Entry.Body);
    }

    [Fact]
    public async Task KeepAQuestionWithItsTagsAndAnswer()
    {
        var capture = ACapture();
        capture.Entry.Title = "Why does the gap close?";
        capture.Entry.Tags = "#physics, lab";
        capture.Entry.Body = "Pairs break.";

        await capture.SaveAsync();

        var kept = Assert.Single(_captures.Kept);
        Assert.Equal("Why does the gap close?", kept.Title);
        Assert.Equal(["physics", "lab"], kept.Tags.Select(tag => tag.Name));
        Assert.Equal("Pairs break.", kept.Body);
    }

    [Fact]
    public async Task KeepAPostForTheDailyLog()
    {
        var capture = ACapture();
        capture.ShowLogPost();
        Assert.Equal("Friday 9 October 2026", capture.Sheet.LogDay);
        capture.Sheet.Body = "A long day in the lab";

        await capture.SaveAsync();

        Assert.Empty(_captures.Kept);
        var post = Assert.Single(_captures.KeptPosts);
        Assert.Equal("A long day in the lab", post.Body);
        Assert.Equal(new DateOnly(2026, 10, 9), post.CreatedOn);
        Assert.Equal(1, _timesClosed);
    }

    [Fact]
    public async Task LeaveAPostOnTheDayItWasBegun()
    {
        var capture = ACapture();
        capture.ShowLogPost();
        capture.Sheet.Body = "A long day in the lab";
        _clock.Advance(TimeSpan.FromDays(1));

        await capture.SaveAsync();

        Assert.Equal(new DateOnly(2026, 10, 9), Assert.Single(_captures.KeptPosts).CreatedOn);
    }

    [Fact]
    public async Task PutAScreenshotOnTheSheetOnScreen()
    {
        _screenshots.Next = AScreenshot();
        var capture = ACapture();
        capture.ShowOther();

        await capture.AddScreenshotAsync();

        Assert.True(capture.LogPost.HasPictures);
        Assert.False(capture.Entry.HasPictures);
    }

    [Fact]
    public async Task KeepTheOtherSheetsWordsForTheNextTime()
    {
        var capture = ACapture();
        capture.Entry.Title = "Why does the gap close?";
        capture.Entry.Tags = "physics";
        capture.ShowLogPost();
        capture.LogPost.Body = "A long day in the lab";

        await capture.SaveAsync();

        Assert.Single(_captures.KeptPosts);
        Assert.Equal(
            UnfinishedCapture.None with { Title = "Why does the gap close?", Tags = "physics" },
            _captures.Unfinished);
        Assert.Equal(1, _timesClosed);
    }

    [Fact]
    public async Task KeepAThoughtOnceWhenTheOtherSheetsWordsCannotBeKept()
    {
        _captures.UnfinishedFailure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.LogPost.Body = "A long day in the lab";
        capture.Entry.Body = "A thought";

        await capture.SaveAsync();
        await capture.SaveAsync();

        Assert.Single(_captures.Kept);
        Assert.Equal(0, _timesClosed);
        Assert.Equal("A long day in the lab", capture.LogPost.Body);
    }

    [Fact]
    public void OpenOnTheSheetThatHasUnfinishedWords()
    {
        Assert.False(ACapture().IsLogPost);
        Assert.True(ACapture(UnfinishedCapture.None with { LogBody = "A long d" }).IsLogPost);
        Assert.False(ACapture(UnfinishedCapture.None with { Title = "Why", LogBody = "A long d" }).IsLogPost);
    }

    [Fact]
    public async Task KeepTagsThatHaveNoEntryYet()
    {
        var capture = ACapture();
        capture.Entry.Tags = "physics";
        Assert.False(capture.Entry.CanSave);

        await capture.CancelAsync();

        Assert.Equal(UnfinishedCapture.None with { Tags = "physics" }, _captures.Unfinished);
    }

    private static NewImage AScreenshot() => new(
        "Screenshot", () => Task.FromResult<Stream>(new MemoryStream([1, 2, 3])));
}
