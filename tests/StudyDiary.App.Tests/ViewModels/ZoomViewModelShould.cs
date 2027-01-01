// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class ZoomViewModelShould
{
    private readonly FakeZoomKeeper _keeper = new();

    [Fact]
    public void BeginAtTheUsualSize()
    {
        var zoom = new ZoomViewModel("page", _keeper);

        Assert.Equal((100, 1.0, "100%"), (zoom.Percent, zoom.Scale, zoom.Text));
        Assert.Empty(_keeper.Percents);
    }

    [Fact]
    public void GoAStepAtATimeAndBack()
    {
        var zoom = new ZoomViewModel("page", _keeper);

        zoom.Larger();
        Assert.Equal(110, zoom.Percent);
        zoom.Smaller();
        zoom.Smaller();
        Assert.Equal(90, zoom.Percent);
        zoom.Reset();
        Assert.Equal(100, zoom.Percent);
    }

    [Fact]
    public void StopAtTheLargestAndTheSmallest()
    {
        var zoom = new ZoomViewModel("page", _keeper);

        for (var i = 0; i < 20; i++)
            zoom.Larger();
        Assert.Equal((300, false, true), (zoom.Percent, zoom.CanBeLarger, zoom.CanBeSmaller));

        for (var i = 0; i < 20; i++)
            zoom.Smaller();
        Assert.Equal((50, true, false), (zoom.Percent, zoom.CanBeLarger, zoom.CanBeSmaller));
    }

    [Fact]
    public void BeAsItWasLeft()
    {
        new ZoomViewModel("page", _keeper).Larger();

        Assert.Equal(110, new ZoomViewModel("page", _keeper).Percent);
        Assert.Equal(100, new ZoomViewModel("answer", _keeper).Percent);
    }

    // The settings file can be written by hand.
    [Theory]
    [InlineData(-5, 50)]
    [InlineData(9000, 300)]
    [InlineData(104, 104)]
    public void KeepWhatItIsGivenWithinReason(int written, int shown)
    {
        _keeper.Percents["page"] = written;

        Assert.Equal(shown, new ZoomViewModel("page", _keeper).Percent);
    }

    [Fact]
    public void GoToTheNextStepFromBetweenTwo()
    {
        _keeper.Percents["page"] = 104;
        var zoom = new ZoomViewModel("page", _keeper);

        zoom.Smaller();

        Assert.Equal(100, zoom.Percent);
    }
}
