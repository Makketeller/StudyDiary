// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Collections.Immutable;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Tests.ViewModels;

public class OutlineViewModelShould
{
    private readonly List<PdfPlace> _gone = [];

    private OutlineViewModel An(params OutlineItem[] items) =>
        new([.. items], [.. Enumerable.Repeat(new PageSize(600, 800), 100)], _gone.Add);

    private static OutlineItem Item(string title, int depth, int page, double? y = null) =>
        new(title, depth, new PdfPlace(page, 0, y));

    private OutlineViewModel APaper() => An(
        Item("Introduction", 0, 1, 500), Item("Methods", 0, 2, 700), Item("Samples", 1, 2, 300),
        Item("Cooling", 1, 3), Item("Results", 0, 5));

    private static IEnumerable<string> Titles(OutlineViewModel outline) => outline.Rows.Select(row => row.Title);

    [Fact]
    public void ShowAShortOneWhole()
    {
        var outline = APaper();

        Assert.Equal(["Introduction", "Methods", "Samples", "Cooling", "Results"], Titles(outline));
        Assert.Equal([false, true, false, false, false], outline.Rows.Select(row => row.HasMore));
    }

    [Fact]
    public void ShowOnlyTheChaptersOfALongOne()
    {
        var outline = An([.. Enumerable.Range(1, 20).SelectMany(i =>
            new[] { Item($"Chapter {i}", 0, i), Item("Section", 1, i), Item("Part", 2, i) })]);

        Assert.Equal(20, outline.Rows.Length);

        outline.Rows[0].Toggle();
        Assert.Equal(["Chapter 1", "Section", "Chapter 2"], Titles(outline).Take(3));
    }

    [Fact]
    public void HideAndShowWhatIsUnderALine()
    {
        var outline = APaper();

        outline.Rows[1].Toggle();
        Assert.Equal(["Introduction", "Methods", "Results"], Titles(outline));

        outline.Rows[1].Toggle();
        Assert.Equal(5, outline.Rows.Length);
    }

    [Theory]
    [InlineData(1, 0, null)] // above the first
    [InlineData(1, 0.4, "Introduction")]
    [InlineData(2, 0.1, "Methods")]
    [InlineData(2, 0.6, "Samples")]
    [InlineData(4, 0, "Cooling")]
    [InlineData(5, -0.01, "Results")]
    [InlineData(3, -0.4, "Samples")] // most of the window is on the page after it
    public void MarkTheLineBeingRead(int page, double down, string? title)
    {
        var outline = APaper();

        outline.Place = new ReadingPlace(page, down);

        Assert.Equal(title, outline.Rows.SingleOrDefault(row => row.IsHere)?.Title);
    }

    [Fact]
    public void MarkAClosedLineForWhatIsInIt()
    {
        var outline = APaper();
        outline.Place = new ReadingPlace(3, 0.5);

        outline.Rows[1].Toggle();

        Assert.True(outline.Rows[1].IsHere);
    }

    [Fact]
    public void GoWhereALineLeadsOrOpenIt()
    {
        var outline = An(new OutlineItem("Part one", 0, null), Item("Chapter", 1, 7));

        outline.Rows[1].Go();
        Assert.Equal([new PdfPlace(7)], _gone);

        outline.Rows[0].Go();
        Assert.Equal(["Part one"], Titles(outline));
        Assert.Single(_gone);
    }
}
