// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class WritingZoomShould
{
    private readonly WritingZoom _zoom = new();

    [Fact]
    public void ChangeOneTextAndLeaveTheOthers()
    {
        _zoom.Question.Smaller();

        Assert.Equal((90, 100, 100), Percents());
        Assert.Equal("Mixed", _zoom.Text);
    }

    [Fact]
    public void ChangeAllOfThemTogether()
    {
        _zoom.Larger();

        Assert.Equal((110, 110, 110), Percents());
        Assert.Equal("110%", _zoom.Text);
    }

    [Fact]
    public void KeepWhatIsLargerThanTheRestLarger()
    {
        _zoom.Preview.Larger();

        _zoom.Smaller();

        Assert.Equal((90, 90, 100), Percents());
    }

    [Fact]
    public void BringAllOfThemBack()
    {
        _zoom.Question.Larger();
        _zoom.Answer.Smaller();

        _zoom.Reset();

        Assert.Equal((100, 100, 100), Percents());
    }

    [Fact]
    public void BeLargerWhileOneOfThemCanBe()
    {
        for (var i = 0; i < 20; i++)
            _zoom.Question.Larger();
        Assert.True(_zoom.CanBeLarger);

        for (var i = 0; i < 20; i++)
            _zoom.Larger();
        Assert.False(_zoom.CanBeLarger);
    }

    [Fact]
    public void AnnounceWhatOneOfThemChanges()
    {
        var announced = new List<string?>();
        _zoom.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        _zoom.Answer.Larger();

        Assert.Contains(nameof(WritingZoom.Text), announced);
    }

    private (int, int, int) Percents() => (_zoom.Question.Percent, _zoom.Answer.Percent, _zoom.Preview.Percent);
}
