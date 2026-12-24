// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SearchWordsShould
{
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\"\"")]
    [InlineData(",")]
    public void BeEmptyWithoutAWord(string typed) => Assert.True(SearchWords.Read(typed).IsEmpty);

    [Theory]
    [InlineData("edge", "Transport along the edge")]
    [InlineData("EDGE", "The edges meet")]
    [InlineData("schrodinger", "The Schrödinger equation")]
    [InlineData("two-dimensional", "A two–dimensional film")]
    [InlineData("edge, film", "A film and its edge")]
    [InlineData("\"edge transport\"", "On edge\ntransport")]
    [InlineData("\"edge transp", "On edge transport")]
    [InlineData("$\\nu$", "where $\\nu$ counts")]
    public void FindAWordAsItIsMeant(string typed, string text) =>
        Assert.Equal(Nearness.Word, Find(typed, text)?.Nearness);

    [Theory]
    [InlineData("edge film", "An edge alone")]
    [InlineData("\"edge transport\"", "transport along the edge")]
    [InlineData("\"edge transport\"", "On edge transprot")]
    public void FindNothingUnlessAllOfItIsThere(string typed, string text) => Assert.Null(Find(typed, text));

    [Fact]
    public void TellAWordFromTheEndOfAnother()
    {
        Assert.Equal(Nearness.WithinAWord, Find("edge", "Our knowledge")?.Nearness);

        var match = Find("edge", "Our knowledge of the edge")!;
        Assert.Equal(Nearness.Word, match.Nearness);
        Assert.Equal(new TextRange(21, 25), Assert.Single(match.Places[0]).Range);
    }

    [Theory]
    [InlineData("trasnport")] // swapped
    [InlineData("tranport")] // left out
    [InlineData("transsport")] // put in
    [InlineData("transpart")] // changed
    public void ForgiveASlipInSpelling(string typed)
    {
        var match = Find(typed, "The transport is slow");

        Assert.Equal(Nearness.CloseSpelling, match?.Nearness);
        Assert.Equal(new TextRange(4, 13), Assert.Single(match!.Places[0]).Range);
    }

    [Theory]
    [InlineData("low-enrgy", "at low-energy scales")]
    [InlineData("enrgy", "at low-energy scales")]
    [InlineData("counterpropagating", "the counter-propagating modes")]
    [InlineData("ferromagentic", "a ferromagnetic film")]
    public void ForgiveASlipBesideAHyphen(string typed, string text) =>
        Assert.Equal(Nearness.CloseSpelling, Find(typed, text)?.Nearness);

    [Theory]
    [InlineData("band", "a bond")] // too short to tell
    [InlineData("10000", "20000")]
    [InlineData("#phsics", "#physics")]
    [InlineData("phase", "phrases")]
    [InlineData("trnsprt", "transport")] // two slips in a short word
    [InlineData("superconductor", "semiconductor")]
    public void NotTakeAnotherWordForASlip(string typed, string text) => Assert.Null(Find(typed, text));

    [Theory]
    [InlineData("topolg")] // left out
    [InlineData("topolgic")]
    [InlineData("tpoolog")] // swapped
    [InlineData("topollogi")] // put in
    [InlineData("topalog")] // changed
    public void ForgiveASlipInAWordStillBeingTyped(string typed)
    {
        SearchedText[] texts = [new("A topological insulator")];
        var words = SearchWords.Read(typed);

        Assert.Null(words.Find(texts));

        var match = words.AsUnfinished().Find(texts);
        Assert.Equal(Nearness.CloseBeginning, match?.Nearness);
        Assert.Equal(new TextRange(2, 13), Assert.Single(match!.Places[0]).Range);
    }

    [Theory]
    [InlineData("topolgic", "the topology")]
    [InlineData("topolgic", "a topo map")]
    [InlineData("bnad", "a bandwidth")] // too short to tell
    [InlineData("logicla", "a topological insulator")] // not where the word begins
    [InlineData("\"topolgic\"", "a topological insulator")]
    public void NotTakeAnotherWordForOneStillBeingTyped(string typed, string text) =>
        Assert.Null(SearchWords.Read(typed).AsUnfinished().Find([new(text)]));

    [Fact]
    public void FindEachWordInAnyOfTheTexts()
    {
        var match = SearchWords.Read("film edge").Find([new("The edge"), new("A film, an edge")])!;

        Assert.Equal([new(new(4, 8), 1)], match.Places[0]);
        Assert.Equal([new(new(2, 6), 0), new(new(11, 15), 1)], match.Places[1]);
    }

    [Fact]
    public void CountAnEntryByTheWordFoundLeastWell() =>
        Assert.Equal(Nearness.CloseSpelling, Find("edge trasnport", "edge transport")?.Nearness);

    [Fact]
    public void FindATagByItsBeginning()
    {
        SearchedText[] texts = [new("Nothing")];

        Assert.NotNull(SearchWords.Read("#PHY").Find(texts, ["physics"]));
        Assert.Null(SearchWords.Read("phy").Find(texts, ["physics"]));
        Assert.Null(SearchWords.Read("#ics").Find(texts, ["physics"]));
        Assert.Null(SearchWords.Read("#").Find(texts, ["physics"]));
    }

    [Fact]
    public void StopCountingAtSomePoint()
    {
        var match = Find("a", string.Concat(Enumerable.Repeat("a ", 10_000)));

        Assert.InRange(match!.Places[0].Length, 1, 100);
    }

    private static SearchMatch? Find(string typed, string text) =>
        SearchWords.Read(typed).Find([new SearchedText(text)]);
}
