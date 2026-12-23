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

public class SearchSnippetShould
{
    private const string Long =
        "Here a sentence goes on and on about many things that have nothing to do with it and then it names the edge "
        + "of the sample and goes on again for so long that nobody would read all of it, and even longer than that, "
        + "until at last it ends.";

    [Fact]
    public void ShowTheSentenceAWordIsIn() =>
        Assert.Equal("Current runs along the [edge].", Around("edge", "It is odd. Current runs along the edge. Then it stops."));

    [Theory]
    [InlineData("See Fig. 2 for the edge.", "See Fig. 2 for the [edge].")]
    [InlineData("Berg et al. found the edge?", "Berg et al. found the [edge]?")]
    [InlineData("First\n\nThe edge\nLast", "The [edge]")]
    [InlineData("edge", "[edge]")]
    public void KnowWhereASentenceEnds(string text, string shown) => Assert.Equal(shown, Around("edge", text));

    [Fact]
    public void CutALongSentenceBetweenWords()
    {
        var shown = Around("edge", Long);

        Assert.StartsWith("…", shown);
        Assert.EndsWith("…", shown);
        Assert.Contains("names the [edge] of the sample", shown);
        Assert.InRange(shown.Length, 100, 210);
        Assert.Contains(' ' + shown.Trim('…').Split(' ')[0] + ' ', Long);
        Assert.Contains(' ' + shown.Trim('…').Split(' ')[^1] + ' ', Long);
    }

    [Fact]
    public void PreferWhereTheWordsAreTogether() =>
        Assert.Equal(
            "The [film] has an [edge].",
            Around("edge film", "An edge first. " + new string('x', 300) + ". The film has an edge."));

    [Fact]
    public void ReachOverSentencesForAllTheWords() =>
        Assert.Equal("The [film] is thin. So is its [edge].", Around("edge film", "The film is thin. So is its edge. End."));

    [Fact]
    public void ShowTheBeginningWithoutAWordInIt() =>
        Assert.Equal("The film is thin.", Around("nothing", "The film is thin. It has an edge."));

    [Fact]
    public void ShowNothingOfAnEmptyText() => Assert.Empty(SearchSnippet.Around(new(""), []));

    [Fact]
    public void LightUpWordsThatShareLettersOnce() =>
        Assert.Equal("On [edges]", Around("edge edges", "On edges"));

    [Fact]
    public void NotCutAWordOfOneLongTextInHalfASign()
    {
        var text = string.Concat(Enumerable.Repeat("𝜈", 300));
        var shown = string.Concat(SearchSnippet.Around(new(text), [new(new(301, 303), 0)]).Select(piece => piece.Text));

        Assert.All(shown.EnumerateRunes(), rune => Assert.NotEqual(0xFFFD, rune.Value));
    }

    // Whatever is typed and wherever it is found, nothing may be cut out of
    // range: tried on texts of every length around the limits.
    [Fact]
    public void ManageEveryPlaceInEveryText()
    {
        foreach (var text in new[] { Long, Long.Replace(' ', 'x'), Long.Replace(' ', '\n'), Long.Replace(" ", ". ") })
        {
            for (var start = 0; start < text.Length; start++)
            {
                // No word begins with a space.
                if (char.IsWhiteSpace(text[start]))
                    continue;

                foreach (var length in new[] { 1, 7, 150 })
                {
                    var end = Math.Min(text.Length, start + length);
                    var pieces = SearchSnippet.Around(new(text), [new(new(start, end), 0)]);
                    Assert.Contains(pieces, piece => piece.IsFound);
                }
            }
        }
    }

    [Theory]
    [InlineData("state", "The [state] is in <\\psi>.")]
    [InlineData("psi", "The state is in $\\[psi]$.")]
    public void DrawAFormulaUnlessTheWordIsInIt(string typed, string shown) =>
        Assert.Equal(shown, Around(typed, new SearchedText(MarkdownReader.AllWords("The state is in $\\psi$."))));

    // As typed it is far longer than there is room for.
    [Theory]
    [InlineData("Here it is ", " and more")]
    [InlineData("Here ", " it is and more")]
    public void NeverCutADrawnFormula(string before, string after)
    {
        var latex = string.Join(" + ", Enumerable.Repeat("x", 100));
        var text = new SearchedText(MarkdownReader.AllWords($"{before}${latex}${after}"));

        Assert.Contains($"<{latex}>", Around("it", text), StringComparison.Ordinal);
    }

    private static string Around(string typed, string text) => Around(typed, new SearchedText(text));

    private static string Around(string typed, SearchedText text)
    {
        var places = SearchWords.Read(typed).Find([text])?.Places[0] ?? ImmutableArray<FoundPlace>.Empty;
        return string.Concat(SearchSnippet.Around(text, places).Select(piece =>
            piece.IsFound ? $"[{piece.Text}]" : piece.Latex is not null ? $"<{piece.Latex}>" : piece.Text));
    }
}
