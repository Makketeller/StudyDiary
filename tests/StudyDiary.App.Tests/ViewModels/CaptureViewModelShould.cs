// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;

namespace StudyDiary.App.Tests.ViewModels;

public class CaptureViewModelShould
{
    // 00:30 at +02:00: still the 8th in UTC, so a day taken from UTC is wrong.
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));

    private readonly FakeCaptures _captures = new();
    private int _timesClosed;

    private CaptureViewModel ACapture(string unfinished = "") => new(
        _captures, new FakeFilePicker(), new ManualTimeProvider(Now), unfinished, closed: () => _timesClosed++);

    [Fact]
    public async Task KeepTheThoughtAndCloseTheWindow()
    {
        var capture = ACapture();
        capture.Body = "The gap closes at 12 K?";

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
        capture.Body = "A thought";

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
        capture.Body = "A thought";

        await capture.SaveAsync();

        Assert.Equal("A thought", capture.Body);
        Assert.Equal("This couldn't be saved. The disk is full.", capture.Problem);
        Assert.Equal(0, _timesClosed);
    }

    [Fact]
    public async Task ForgetTheProblemOnceSavingWorks()
    {
        _captures.Failure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.Body = "A thought";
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
        Assert.Equal("", _captures.Unfinished);
    }

    [Fact]
    public async Task KeepCancelledWordsForTheNextTime()
    {
        var capture = ACapture();
        capture.Body = "Half a thou";

        Assert.False(capture.CanClose);
        await capture.CancelAsync();

        Assert.Equal("Half a thou", _captures.Unfinished);
        Assert.Empty(_captures.Kept);
        Assert.Equal(1, _timesClosed);
        Assert.True(capture.CanClose);
    }

    [Fact]
    public void BeginWithTheWordsOfTheLastTime()
    {
        var capture = ACapture(unfinished: "Half a thou");

        Assert.Equal("Half a thou", capture.Body);
        Assert.True(capture.CanSave);
    }

    [Fact]
    public async Task CloseTheSecondTimeWhenTheWordsCannotBeKept()
    {
        _captures.Failure = new IOException("The disk is full.");
        var capture = ACapture();
        capture.Body = "Half a thou";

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
        capture.Body = "Half a thou";
        await capture.CancelAsync();

        capture.Body = "Half a thought";

        Assert.False(capture.CanClose);
    }

    [Fact]
    public void ShowOnlyTheImagesInTheText()
    {
        var capture = ACapture();
        var announced = new List<string?>();
        capture.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        Assert.Null(capture.Images);

        capture.Body = "Look:\n![Pasted image](a3f2c9d1b07e.png)\nand **this**";

        Assert.Equal("![](a3f2c9d1b07e.png)", capture.Images);
        Assert.Contains(nameof(CaptureViewModel.Images), announced);
    }
}
