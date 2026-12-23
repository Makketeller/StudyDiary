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

public class WholeParagraphShould
{
    private const string Whole =
        "The edge of a thin film carries a current that the middle does not carry, as was seen in many films "
        + "of every width.";

    private static readonly string[] Start =
        ["  The edge of a thin film carries a cur¬", "rent that the middle does not carry, as"];

    private static readonly string[] End = ["was seen in many films of every width."];

    private static async Task<ImmutableArray<ParagraphPart>> FindAsync(string words, params PageWriter[] pages)
    {
        var texts = pages.Select(page => page.Read()).ToList();
        var on = Array.FindIndex(pages, page => page.Has(words));
        return await new WholeParagraph(pages.Length, page => Task.FromResult(texts[page - 1]))
            .FindAsync(on + 1, texts[on], pages[on].IndexOf(words));
    }

    private static async Task<string> ReadAsync(string words, params PageWriter[] pages) =>
        WholeParagraph.Read(await FindAsync(words, pages));

    // A note is smaller than the text, and stands between the columns.
    private static PageWriter TwoColumns() => new PageWriter()
        .Lines(50, 700, Start)
        .Line("1 A note at the foot of the page.", 50, 760, size: 8)
        .Lines(320, 50, End)
        .Lines(320, 62, "  Another paragraph begins here, and it", "goes on for a second line and then for", "a third.");

    [Theory]
    [InlineData("edge")]
    [InlineData("seen in")] // from its other end
    public async Task GoOnInTheNextColumn(string words) => Assert.Equal(Whole, await ReadAsync(words, TwoColumns()));

    [Theory]
    [InlineData("edge")]
    [InlineData("seen in")]
    public async Task GoOnOnTheNextPage(string words)
    {
        var first = new PageWriter().Lines(50, 700, Start).Line("12", 170, 780);
        var second = new PageWriter().Line("On thin films", 150, 20).Lines(50, 50, End);

        var parts = await FindAsync(words, first, second);

        Assert.Equal([1, 2], parts.Select(part => part.Page));
        Assert.Equal(Whole, WholeParagraph.Read(parts));
    }

    [Fact]
    public async Task GoOnPastAPageOfFigures() => Assert.Equal(Whole, await ReadAsync(
        "edge",
        new PageWriter().Lines(50, 700, Start),
        new PageWriter().Lines(50, 700, "Figure 2: The current in the films and the", "field at which it was measured"),
        new PageWriter().Lines(50, 50, End)));

    [Fact]
    public async Task MakeAWordWholeThatTwoPagesShare() => Assert.Equal(
        "The edge of a thin film carries a current, and its middle never does.",
        await ReadAsync(
            "edge",
            new PageWriter().Lines(50, 700, "  The edge of a thin film", "carries a current, and its mid-"),
            new PageWriter().Lines(50, 50, "dle never does.")));

    [Fact]
    public async Task EndWhereASentenceDoes()
    {
        var first = new PageWriter().Lines(50, 700, "The edge of a thin film carries a current", "that the middle of it does not carry.[12]");
        var second = new PageWriter().Lines(50, 50, "Another one begins without any space", "before it.");

        Assert.Single(await FindAsync("edge", first, second));
        Assert.Single(await FindAsync("Another", first, second));
    }

    [Theory]
    [InlineData("  A new one that is pushed in begins", "here and ends.")]
    [InlineData("1. A list begins here, and its first", "line is this.")]
    public async Task NotGoOnInWhatBeginsAnother(string line, string next) => Assert.Single(await FindAsync(
        "edge", new PageWriter().Lines(50, 700, Start), new PageWriter().Lines(50, 50, line, next)));

    [Fact]
    public async Task NotJoinWhatAFormulaStandsBetween()
    {
        var page = new PageWriter()
            .Lines(50, 100, "The current at the edge of a film grows", "with the field until it is as large as")
            .Line("I = G V", 120, 142, isMath: true)
            .Lines(50, 172, "where the last two are the conductance", "and the voltage.");

        Assert.Single(await FindAsync("edge", page));
        Assert.Single(await FindAsync("voltage", page));
    }

    // A journal's name over the page can come last in the PDF.
    [Fact]
    public async Task NotBeginInAHeadingOfThePageBefore()
    {
        var first = new PageWriter().Lines(50, 700, Start).Lines(50, 20, "Selected for the front of", "the journal of thin films");

        Assert.Equal(Whole, await ReadAsync("seen in", first, new PageWriter().Lines(50, 50, End)));
    }
}
