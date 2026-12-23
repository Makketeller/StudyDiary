// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PageTextShould
{
    private static string ParagraphAt(PageWriter page, string words)
    {
        var text = page.Read();
        return text.Read(text.ParagraphAt(page.IndexOf(words)));
    }

    // Two columns, the first of two paragraphs, the second of one and a heading.
    private static PageWriter TwoColumns() => new PageWriter()
        .Lines(50, 100,
            "The edge of a thin film carries a cur¬",
            "rent that the middle does not carry at",
            "all, as was seen in 2019.",
            "  We measured it in twelve films, and the",
            "current was there in every one of them,",
            "also in the thickest.")
        .Line("Results", 320, 100, size: 14)
        .Lines(320, 130,
            "The current grows with the field until",
            "it stops at a value that depends on the",
            "width.");

    // Paragraphs

    [Fact]
    public void ReadTheParagraphOfALetterAndNoMore()
    {
        var page = new PageWriter()
            .Line("Results", 50, 60, size: 14)
            .Lines(50, 100, "The first line of the text goes on to", "the second and ends there.")
            .Lines(50, 150, "Another one begins after a wide gap", "and ends as well.");

        Assert.Equal("Results", ParagraphAt(page, "Results"));
        Assert.Equal("The first line of the text goes on to the second and ends there.", ParagraphAt(page, "second"));
        Assert.Equal("Another one begins after a wide gap and ends as well.", ParagraphAt(page, "Another"));
    }

    [Fact]
    public void KeepTheColumnsApart()
    {
        Assert.Equal(
            "The current grows with the field until it stops at a value that depends on the width.",
            ParagraphAt(TwoColumns(), "stops"));
    }

    [Fact]
    public void BeginAParagraphWhereALineIsPushedIn()
    {
        var page = new PageWriter()
            .Lines(50, 100, "The edge of a thin film carries a line", "that the middle does not carry at all.")
            .Line("We measured it in twelve films, and", 65, 124)
            .Lines(50, 136, "the line was there in every one of them", "also in the thickest of the films.");

        Assert.StartsWith("We measured", ParagraphAt(page, "thickest"), StringComparison.Ordinal);
        Assert.EndsWith("at all.", ParagraphAt(page, "middle"), StringComparison.Ordinal);
    }

    [Fact]
    public void TakeOneReferenceFromAList()
    {
        var page = new PageWriter()
            .Line("[1] A. Author, Edges in thin films, J. F.", 50, 100)
            .Line("12, 34 (2024).", 70, 112)
            .Line("[2] B. Berg, Middles in thick films, J. F.", 50, 124)
            .Line("56, 78 (2025).", 70, 136);

        Assert.Equal("[2] B. Berg, Middles in thick films, J. F. 56, 78 (2025).", ParagraphAt(page, "Middles"));
    }

    // Without numbers, only the lines that end early tell where one begins.
    [Fact]
    public void TakeOneReferenceFromAListWithoutNumbers()
    {
        var page = new PageWriter()
            .Line("Author, A., Edges in thin films, J. Film", 50, 100)
            .Line("12, 34 (2024).", 70, 112)
            .Line("Berg, B., Middles in the thick film, J. ", 50, 124)
            .Line("Films 56, 78 (2025), and other pages", 70, 136)
            .Line("Ceder, C., Films without any edge, J. Fi", 50, 148)
            .Line("90, 12 (2026).", 70, 160);

        Assert.Equal("Author, A., Edges in thin films, J. Film 12, 34 (2024).", ParagraphAt(page, "2024"));
        Assert.StartsWith("Ceder", ParagraphAt(page, "2026"), StringComparison.Ordinal);
    }

    [Fact]
    public void NotTakeANumberInASentenceForAListMark()
    {
        var page = new PageWriter()
            .Line("• The films are described in the part", 50, 100)
            .Line("4. Any other film is described in the", 60, 112)
            .Line("last part of the text.", 60, 124);

        Assert.StartsWith("•", ParagraphAt(page, "Any other"), StringComparison.Ordinal);
    }

    // Set as the letters above the bar, the ones below it, and the rest of the
    // line, each apart.
    [Fact]
    public void GoOnPastAFractionInALine()
    {
        var page = new PageWriter()
            .Line("The products are scaled by a factor of", 50, 100)
            .Line("just", 50, 112)
            .Line("1", 78, 109, size: 7)
            .Line("dk", 76, 117, size: 7)
            .Line(". It is learned, and it is the same in", 86, 112)
            .Line("every layer of the network.", 50, 124);

        var paragraph = ParagraphAt(page, "every");

        Assert.StartsWith("The products", paragraph, StringComparison.Ordinal);
        Assert.Contains("just 1 dk . It is learned", paragraph);
    }

    [Fact]
    public void TakeInALastWordThatIsShorterThanTheFirstLineIsPushedIn()
    {
        var page = new PageWriter()
            .Line("In this limit the metric that we have", 70, 100)
            .Line("becomes", 50, 112);

        Assert.EndsWith("we have becomes", ParagraphAt(page, "limit"), StringComparison.Ordinal);
    }

    // Words

    [Fact]
    public void MakeABrokenWordWhole()
    {
        Assert.StartsWith(
            "The edge of a thin film carries a current that", ParagraphAt(TwoColumns(), "edge"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a two-", "dimensional film", "a two-dimensional film")] // the page has it elsewhere
    [InlineData("the wave-", "guides", "the waveguides")]
    [InlineData("the Bose-", "Einstein gas", "the Bose-Einstein gas")]
    [InlineData("from 10-", "fold to", "from 10-fold to")]
    public void KeepAHyphenThatBelongsToTheWord(string first, string second, string whole)
    {
        var page = new PageWriter()
            .Line("The film is two-dimensional.", 50, 40)
            .Lines(50, 100, first.TrimEnd('-') + "¬", second);

        Assert.Equal(whole, ParagraphAt(page, first.TrimEnd('-')));
    }

    [Fact]
    public void WriteLettersSetAsOneAsTheyAreSpelled() =>
        Assert.Equal("efficient flow", ParagraphAt(new PageWriter().Line("e\uFB03cient \uFB02ow", 50, 100), "cient"));

    [Fact]
    public void PutAnEmptyLineBetweenParagraphs()
    {
        var page = new PageWriter().Line("One.", 50, 100).Line("Two.", 50, 150).Read();

        Assert.Equal("One.\n\nTwo.", page.Read(new TextRange(0, page.LetterAt(new(68, 155))!.Value + 1)));
    }

    // Places

    [Fact]
    public void FindTheLetterUnderAPoint()
    {
        var page = new PageWriter().Line("abc", 50, 100).Line("def", 50, 112);
        var text = page.Read();

        Assert.Equal(page.IndexOf("b"), text.LetterAt(new(57, 105)));
        Assert.Equal(page.IndexOf("e"), text.LetterAt(new(57, 118)));
        Assert.Null(text.LetterAt(new(200, 105)));
    }

    [Fact]
    public void ReachTheEndOfTheLineWhenDraggedPastIt()
    {
        var page = new PageWriter().Line("abc", 50, 100).Line("def", 50, 112);

        Assert.Equal(page.IndexOf("c"), page.Read().NearestLetter(new(300, 105)));
        Assert.Equal(page.IndexOf("d"), page.Read().NearestLetter(new(10, 700)));
    }

    [Fact]
    public void MarkEachLineOfWhatIsPicked()
    {
        var page = new PageWriter().Line("abc", 50, 100).Line("def", 50, 112);

        var places = page.Read().PlacesOf(TextRange.Between(page.IndexOf("e"), page.IndexOf("b")));

        Assert.Equal([new PageRect(55, 100, 65, 110), new PageRect(50, 112, 60, 122)], places);
    }

    // Finding

    [Theory]
    [InlineData("CURRENT", 3)]
    [InlineData("  does   not ", 1)]
    [InlineData("carry at all", 1)] // over the end of a line
    [InlineData("carries a current that", 1)] // over a broken word
    [InlineData("nothing", 0)]
    [InlineData(" ", 0)]
    public void FindWordsHoweverThePageSetsThem(string words, int count) =>
        Assert.Equal(count, TwoColumns().Read().Find(words).Length);

    [Fact]
    public void SayWhereItFoundThem()
    {
        var page = new PageWriter().Line("one two", 50, 100).Read();

        var found = Assert.Single(page.Find("TWO"));

        Assert.Equal("two", page.Read(found));
        Assert.Equal([new PageRect(70, 100, 85, 110)], page.PlacesOf(found));
    }

    // A page without letters

    [Fact]
    public void KnowAPictureFromAPageOfText()
    {
        Assert.False(PageText.Empty.HasText);
        Assert.Null(PageText.Empty.LetterAt(new(100, 100)));
        Assert.Null(PageText.Empty.NearestLetter(new(100, 100)));
        Assert.Empty(PageText.Empty.Find("one"));
        Assert.True(TwoColumns().Read().HasText);
    }

    [Theory]
    [InlineData("Schr¨odinger, K¨onig", "Schrödinger, König")]
    [InlineData("Poincar´e, na¨ıve", "Poincaré, naïve")]
    [InlineData("˚Angstr¨om", "Ångström")]
    [InlineData("the spin σˆz and k˜x", "the spin σˆz and k˜x")]
    [InlineData("in ¨ context ´", "in ¨ context ´")]
    public void JoinAnAccentToItsLetter(string placed, string read)
    {
        var text = new PageWriter().Line(placed, 50, 50).Read();

        Assert.Equal(read, text.Words);
        Assert.Single(text.Find(read.Split(' ')[^1]));
    }

    [Fact]
    public void FindAWordWithAnAccentWhereItIs()
    {
        var writer = new PageWriter().Line("by K¨onig in", 50, 50);

        Assert.Equal([new TextRange(3, 9)], writer.Read().Find("könig"));
    }
}
