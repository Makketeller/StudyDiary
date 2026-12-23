// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class LineNumbersShould
{
    private static readonly string[] Words =
    [
        "The edge of a thin film carries a", "current that the middle does not carry", "at all, as was seen in 2019.",
        "It was there in every one of the films", "and at every field.",
    ];

    // Each line as the engine gives it, with its number at the left or right.
    private static PageWriter Numbered(int first, bool atTheRight = false, double size = 6, int count = 5, int step = 1)
    {
        var page = new PageWriter();
        for (var i = 0; i < count; i++)
        {
            var (words, number, top) = (Words[i % 5], $"{first + step * i}", 100 + 12 * i);
            // A line and its number are one line to the engine.
            if (atTheRight)
                page.Part(words, 50, top).Part(" ", 50, top).Line(number, 300, top + 3, size: size);
            else
                page.Part(number, 30, top + 3, size).Part(" ", 30, top).Line(words, 50, top);
        }

        return page;
    }

    private const string Whole =
        "The edge of a thin film carries a current that the middle does not carry at all, as was seen in 2019. "
        + "It was there in every one of the films and at every field.";

    private static string TextOf(PageWriter page)
    {
        var text = page.Read();
        return text.Read(text.ParagraphAt(page.IndexOf("edge")));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(8, false)] // over 9 to 10
    [InlineData(120, true)]
    public void LeaveTheNumbersOfAManuscriptOut(int first, bool atTheRight) =>
        Assert.Equal(Whole, TextOf(Numbered(first, atTheRight)));

    [Fact]
    public void LeaveOutNumbersThatCountInFives() => Assert.Equal(Whole, TextOf(Numbered(5, step: 5)));

    [Fact]
    public void LeaveOutLargeNumbersWhenThereAreMany() =>
        Assert.DoesNotContain("11", TextOf(Numbered(1, size: 10, count: 15)));

    [Fact]
    public void KeepTheNumbersOfAShortTable() =>
        Assert.StartsWith("1 The edge", TextOf(Numbered(1, size: 10)), StringComparison.Ordinal);

    [Fact]
    public void KeepNumbersThatDoNotCountOn()
    {
        var page = new PageWriter();
        foreach (var (number, i) in new[] { "12", "7", "31", "8", "19" }.Select((number, i) => (number, i)))
            page.Part(number, 30, 103 + 12 * i, size: 6).Part(" ", 30, 100).Line(Words[i], 50, 100 + 12 * i);

        Assert.StartsWith("12 The edge", TextOf(page), StringComparison.Ordinal);
    }

    [Fact]
    public void MakeAWordWholeThatIsBrokenBeforeANumber()
    {
        var page = new PageWriter();
        string[] lines = ["The edge of a film carries a cur-", "rent that lasts for as long as the", "field does, and it is the same in", "every film."];
        for (var i = 0; i < lines.Length; i++)
            page.Part(lines[i], 50, 100 + 12 * i).Part(" ", 50, 100).Line($"{i + 1}", 300, 103 + 12 * i, size: 6);

        Assert.StartsWith("The edge of a film carries a current that", TextOf(page), StringComparison.Ordinal);
    }

    [Fact]
    public void KeepAHeadingsOwnNumberBesideThatOfItsLine()
    {
        var page = Numbered(2).Part("7", 30, 203, size: 6).Part(" ", 30, 200).Line("3 Results", 50, 200);
        var text = page.Read();

        Assert.Equal("3 Results", text.Read(text.ParagraphAt(page.IndexOf("Results"))));
    }
}
