// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SearchedTextShould
{
    [Theory]
    [InlineData("Schrödinger", "schrodinger")]
    [InlineData("ÅNGSTRÖM", "angstrom")]
    [InlineData("Ørsted, Łódź", "orsted, lodz")]
    [InlineData("two–dimensional\nfilm", "two-dimensional film")]
    [InlineData("“don’t”", "\"don't\"")]
    [InlineData("5 µm of 𝜈, ½, 漢字 ß", "5 μm of 𝜈, ½, 漢字 ß")]
    public void LookPastWhatASearchDoesNotMean(string text, string folded) =>
        Assert.Equal(folded, SearchedText.Fold(text));

    [Fact]
    public void KeepEveryPlace()
    {
        var everything = string.Concat(Enumerable.Range(1, char.MaxValue).Select(code => (char)code));

        Assert.Equal(everything.Length, SearchedText.Fold(everything).Length);
    }
}
