// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class BookPagesShould
{
    private const double Page = 100;

    // A name of 10 with a space of 5 over it, and a post under it.
    private static ImmutableArray<BookBlock> ADay(double height, params double[] breaks) =>
        [new BookBlock(10, 5, []), new BookBlock(height, 0, [.. breaks])];

    // "day.block from-to" for each piece, page by page.
    private static string[] PagesOf(params ImmutableArray<BookBlock>[] days) =>
        [.. BookPages.Of(days, Page, heading: 20).Select(pieces => string.Join(
            ", ", pieces.Select(piece => $"{piece.Day}.{piece.Block} {piece.From}-{piece.To}")))];

    [Fact]
    public void PutDaysUnderEachOtherWhileTheyFit() =>
        // 20 for the month, 30 for the one and 5 + 45 for the other.
        Assert.Equal(["0.0 0-10, 0.1 0-20, 1.0 0-10, 1.1 0-35"], PagesOf(ADay(20), ADay(35)));

    [Fact]
    public void BeginAPageRatherThanSplitADayThatFitsOnOne() =>
        Assert.Equal(
            ["0.0 0-10, 0.1 0-20", "1.0 0-10, 1.1 0-36"],
            PagesOf(ADay(20), ADay(36, 10, 20, 30)));

    [Fact]
    public void LetALongDayGoOnWhereItsLinesEnd() =>
        Assert.Equal(
            ["0.0 0-10, 0.1 0-20, 1.0 0-10, 1.1 0-30", "1.1 30-120", "1.1 120-140, 2.0 0-10, 2.1 0-5"],
            PagesOf(ADay(20), ADay(140, 30, 60, 90, 120), ADay(5)));

    [Fact]
    public void KeepTheNameOfALongDayWithItsFirstLines() =>
        Assert.Equal(
            ["0.0 0-10, 0.1 0-20", "1.0 0-10, 1.1 0-80", "1.1 80-130"],
            PagesOf(ADay(20), ADay(130, 40, 80)));

    [Fact]
    public void BeginTheMonthUnderItsNameWhateverComesFirst() =>
        Assert.Equal(
            ["0.0 0-10, 0.1 0-50", "0.1 50-90"],
            PagesOf(ADay(90, 50)));

    [Fact]
    public void LoseNothingOfWhatIsHigherThanAPage()
    {
        var pages = BookPages.Of([ADay(250)], Page, heading: 20);

        var parts = pages.SelectMany(page => page).Where(piece => piece.Block == 1).ToList();
        Assert.Equal(0, parts[0].From);
        Assert.Equal(250, parts[^1].To);
        Assert.All(parts.Zip(parts.Skip(1)), pair => Assert.Equal(pair.First.To, pair.Second.From));
        Assert.All(parts, part => Assert.InRange(part.To - part.From, 1, Page));
    }
}
