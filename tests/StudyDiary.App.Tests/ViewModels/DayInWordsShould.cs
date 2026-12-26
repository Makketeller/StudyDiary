// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>What the card on memory lane makes of a day's log.</summary>
public class DayInWordsShould
{
    private const string Plot = "![plot.png](3b91c07ae5d2.png)";

    private static DayInWords Of(params string[] posts)
    {
        var at = new DateTimeOffset(2025, 12, 23, 9, 0, 0, TimeSpan.FromHours(1));
        return DayInWords.Of([.. posts.Select(post => DayLog.Create(post, new DateOnly(2025, 12, 23), at))]);
    }

    private static IEnumerable<string> Words(DayInWords day) => day.Posts.Select(post => post.Body);

    [Fact]
    public void PutTheOnlyPictureBesideTheWords()
    {
        var day = Of("Checked every cable.", $"It works:\n\n{Plot}\n\nFika on me.");

        Assert.Equal(Plot, day.Picture);
        Assert.Equal(["Checked every cable.", "It works:\n\nFika on me."], Words(day));
    }

    [Fact]
    public void LeaveOutAPostThatWasOnlyThePicture()
    {
        var day = Of("It works.", Plot);

        Assert.Equal(Plot, day.Picture);
        Assert.Equal(["It works."], Words(day));
    }

    [Theory]
    [InlineData(Plot)]
    [InlineData($"{Plot}\n\nand\n\n{Plot}")]
    [InlineData($"The button {Plot} is here.")]
    [InlineData($"- {Plot}\n- Two")]
    [InlineData("No picture")]
    public void LeaveEverythingWhereItWasOtherwise(string post)
    {
        var day = Of(post);

        Assert.Null(day.Picture);
        Assert.Equal([post], Words(day));
    }

    [Theory]
    [InlineData("Cake at three o'clock.", true)]
    [InlineData("With **bold** and $x^2$.", true)]
    [InlineData("One.\n\nTwo.", false)]
    [InlineData("- One", false)]
    [InlineData(Plot, false)]
    public void KnowASingleLine(string post, bool expected) => Assert.Equal(expected, Of(post).IsOneLine);

    [Fact]
    public void NotTakeALongLineOrTwoPostsForOne()
    {
        Assert.False(Of(new string('a', 141)).IsOneLine);
        Assert.False(Of("One", "Two").IsOneLine);
        Assert.False(Of().IsOneLine);
    }
}
