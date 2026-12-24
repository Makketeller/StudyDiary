// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class ScreenPartWindowShould
{
    private static readonly PixelSize Picture = new(3000, 1500);

    [Fact]
    public void FindTheMarkedPixelsOnAnOrdinaryScreen() =>
        Assert.Equal(
            new PixelRect(100, 200, 300, 400),
            ScreenPartWindow.PixelsUnder(new Rect(100, 200, 300, 400), new Size(3000, 1500), Picture));

    [Fact]
    public void FindTheMarkedPixelsWhereWindowsShowsEverythingLarger() =>
        Assert.Equal(
            new PixelRect(150, 300, 450, 600),
            ScreenPartWindow.PixelsUnder(new Rect(100, 200, 300, 400), new Size(2000, 1000), Picture));

    [Fact]
    public void TakeEveryPixelThatIsTouched() =>
        Assert.Equal(
            new PixelRect(1, 1, 3, 3),
            ScreenPartWindow.PixelsUnder(new Rect(1.2, 1.2, 2.1, 2.1), new Size(3000, 1500), Picture));

    [Fact]
    public void StayWithinTheScreen() =>
        Assert.Equal(
            new PixelRect(2900, 1400, 100, 100),
            ScreenPartWindow.PixelsUnder(new Rect(2900, 1400, 200, 200), new Size(3000, 1500), Picture));
}
