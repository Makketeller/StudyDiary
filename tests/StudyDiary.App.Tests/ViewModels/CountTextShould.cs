// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class CountTextShould
{
    [Theory]
    [InlineData(0, "Nothing")]
    [InlineData(1, "One thing")]
    [InlineData(2, "Two things")]
    [InlineData(13, "Thirteen things")]
    [InlineData(14, "14 things")]
    public void SayHowManyThings(int count, string text) => Assert.Equal(text, CountText.Things(count));
}
