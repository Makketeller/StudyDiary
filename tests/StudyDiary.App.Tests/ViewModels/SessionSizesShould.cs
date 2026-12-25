// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SessionSizesShould
{
    [Theory]
    [InlineData(null, 10)]
    [InlineData(5, 5)]
    [InlineData(30, 30)]
    [InlineData(0, 10)]
    [InlineData(7, 10)]
    public void UseTheDefaultForAnythingNotOffered(int? kept, int expected) =>
        Assert.Equal(expected, SessionSizes.From(kept));
}
