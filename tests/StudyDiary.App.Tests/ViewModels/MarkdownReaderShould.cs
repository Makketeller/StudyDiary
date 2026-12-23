// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class MarkdownReaderShould
{
    [Theory]
    [InlineData("First\nSecond\r\nThird", "First\nSecond\nThird")]
    [InlineData("First\n\n\nSecond", "First\n\nSecond")]
    [InlineData("a < b && c > d, 50% of $5", "a < b && c > d, 50% of $5")]
    [InlineData("snake_case_name and <b>tag</b>", "snake_case_name and <b>tag</b>")]
    [InlineData("a * b * c", "a * b * c")]
    [InlineData("**not closed", "**not closed")]
    public void ShowPlainTextAsItWasWritten(string body, string shown)
    {
        var prose = Assert.IsType<ProsePart>(Assert.Single(MarkdownReader.Read(body)));

        Assert.Equal(new TextPiece(shown), Assert.Single(Joined(prose)));
    }

    [Fact]
    public void KnowBoldItalicAndCodeInAnyMix()
    {
        Assert.Equal(
            [
                new("a "), new("bold", TextStyle.Bold), new(" "), new("both", TextStyle.Bold | TextStyle.Italic),
                new(" "), new("x*y*z", TextStyle.Code),
            ],
            Prose("a **bold** ***both*** `x*y*z`"));
    }

    [Theory]
    [InlineData("[here](https://example.org/a)", "here", "https://example.org/a")]
    [InlineData("https://example.org/a", "https://example.org/a", "https://example.org/a")]
    [InlineData("<me@example.org>", "me@example.org", "mailto:me@example.org")]
    public void MakeAddressesLinks(string body, string words, string address) =>
        Assert.Equal([new(words, TextStyle.Plain, new Uri(address))], Prose(body));

    // What the link button leaves when only one half is filled in, and what
    // people type for an address.
    [Theory]
    [InlineData("[here](www.example.org)", "here", "https://www.example.org")]
    [InlineData("[here](example.org/a?b=c)", "here", "https://example.org/a?b=c")]
    [InlineData("[here]( https://example.org )", "here", "https://example.org")]
    [InlineData("[here](me@example.org)", "here", "mailto:me@example.org")]
    [InlineData("[https://example.org/a]()", "https://example.org/a", "https://example.org/a")]
    [InlineData("[www.example.org]()", "www.example.org", "https://www.example.org")]
    [InlineData("[](https://example.org/a)", "https://example.org/a", "https://example.org/a")]
    [InlineData("[](www.example.org)", "www.example.org", "https://www.example.org")]
    [InlineData("www.example.org", "www.example.org", "https://www.example.org")]
    [InlineData("[a (b)](https://example.org/a_(b))", "a (b)", "https://example.org/a_(b)")]
    public void UnderstandALinkAsPeopleWriteIt(string body, string words, string address) =>
        Assert.Equal([new(words, TextStyle.Plain, new Uri(address))], Prose(body));

    // An image from anywhere but the diary's own folder is never fetched.
    [Theory]
    [InlineData("[run](file:///usr/bin/env)")]
    [InlineData("[run](javascript:alert)")]
    [InlineData("[later]()")]
    [InlineData("[]()")]
    [InlineData("[see](chapter 3)")]
    [InlineData("[see](C:/notes/a.txt)")]
    [InlineData("[see](notes/a.txt)")]
    [InlineData("![plot](https://example.org/plot.png)")]
    [InlineData("![plot](plot.png)")]
    [InlineData("![plot](../a3f2c9d1b07e.png)")]
    [InlineData("![plot](file:///home/me/a3f2c9d1b07e.png)")]
    [InlineData("[1]: https://example.org")]
    public void ShowWhatItDoesNotOpenAsItWasTyped(string body) =>
        Assert.Equal([new(body)], Prose(body));

    [Fact]
    public void KeepALinkDefinitionWhereItStands()
    {
        Assert.Equal(
            "Before\n\n[1]: https://example.org\n\nAfter",
            string.Concat(Prose("Before\n\n[1]: https://example.org\n\nAfter").Select(piece => piece.Text)));
    }

    [Fact]
    public void ReadHeadingsRulesQuotesAndCode()
    {
        var parts = MarkdownReader.Read("## Why\ntext\n\n---\n> said\n\n```python\ndef f():\n    pass\n```");

        Assert.Collection(parts,
            part => Assert.Equal((2, "Why"), part is HeadingPart h ? (h.Level, h.Pieces[0].Text) : default),
            part => Assert.IsType<ProsePart>(part),
            part => Assert.IsType<RulePart>(part),
            part => Assert.IsType<ProsePart>(Assert.Single(Assert.IsType<QuotePart>(part).Parts)),
            part => Assert.Equal(new CodePart("def f():\n    pass"), part));
    }

    [Fact]
    public void ReadListsInsideLists()
    {
        var outer = Assert.IsType<ListPart>(Assert.Single(MarkdownReader.Read("3. three\n   - inner\n4. four")));

        Assert.Equal(["3.", "4."], outer.Items.Select(item => item.Mark));
        var inner = Assert.IsType<ListPart>(outer.Items[0].Parts[1]);
        Assert.Equal("•", Assert.Single(inner.Items).Mark);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public void FindNothingInAnEmptyBody(string body) => Assert.Empty(MarkdownReader.Read(body));

    [Fact]
    public void StillShowTextNestedTooDeepToRead()
    {
        var body = new string('>', 20_000) + " deep";

        Assert.Equal([new(body)], Prose(body));
    }

    [Fact]
    public void GiveTheLinesWithoutTheirMarks()
    {
        Assert.Equal(
            ["Why", "a bold word", "one", "two", "x = 1"],
            MarkdownReader.PlainLines("# Why\n\na **bold** word\n\n- one\n- [two](https://example.org)\n\n---\n```\nx = 1\n```"));
    }

    [Fact]
    public void ReadAnImageOnALineOfItsOwn() =>
        Assert.Equal([new ImagePart(Image, "plot.png")], MarkdownReader.Read($"![plot.png]({Image})"));

    [Theory]
    [InlineData("Before ![p](a3f2c9d1b07e.png) after")]
    [InlineData("Before\n![p](a3f2c9d1b07e.png)\nafter")]
    [InlineData("Before\n\n![p](a3f2c9d1b07e.png)\n\nafter")]
    public void PutAnImageBetweenTheWordsAroundIt(string body) =>
        Assert.Collection(MarkdownReader.Read(body),
            part => Assert.Equal("Before", Assert.Single(Assert.IsType<ProsePart>(part).Pieces).Text),
            part => Assert.Equal(new ImagePart(Image, "p"), part),
            part => Assert.Equal("after", Assert.Single(Assert.IsType<ProsePart>(part).Pieces).Text));

    [Fact]
    public void FindImagesInsideListsQuotesAndHeadings()
    {
        var parts = MarkdownReader.Read($"- one ![p]({Image})\n\n> ![p]({Image})\n\n# Why ![p]({Image})");

        var image = new ImagePart(Image, "p");
        Assert.Equal(image, Assert.IsType<ListPart>(parts[0]).Items[0].Parts[1]);
        Assert.Equal(image, Assert.Single(Assert.IsType<QuotePart>(parts[1]).Parts));
        Assert.IsType<HeadingPart>(parts[2]);
        Assert.Equal(image, parts[3]);
    }

    [Theory]
    [InlineData("plot.png")]
    [InlineData("my_long_file_name.png")]
    [InlineData("www.example.org.png")]
    [InlineData("__init__ [final] (2) *new* \\ `x` $E$ & <b>.png")]
    [InlineData("Skärmbild från 2026-12-22 14-30-00.png")]
    public void ReadBackTheLabelAnImageWasGiven(string label) =>
        Assert.Equal(
            [new ImagePart(Image, label)], MarkdownReader.Read(Formatting.ImageReference(label, Image)));

    [Fact]
    public void LeaveImagesOutOfTheLinesWhenThereAreWords() =>
        Assert.Equal(["What is this?"], MarkdownReader.PlainLines($"What is this?\n![plot.png]({Image})"));

    [Fact]
    public void ListOnlyImagesByTheirLabels() =>
        Assert.Equal(["plot.png", "Image"], MarkdownReader.PlainLines($"![plot.png]({Image})\n![]({Image})"));

    private const string Image = "a3f2c9d1b07e.png";

    private static IEnumerable<TextPiece> Prose(string body) =>
        Joined(Assert.IsType<ProsePart>(Assert.Single(MarkdownReader.Read(body))));

    // The empty line between paragraphs is a piece of its own, which is
    // nobody's business but the reader's.
    private static List<TextPiece> Joined(ProsePart prose)
    {
        var joined = new List<TextPiece>();
        foreach (var piece in prose.Pieces)
        {
            if (joined.Count > 0 && joined[^1] is var last && last with { Text = "" } == piece with { Text = "" })
                joined[^1] = last with { Text = last.Text + piece.Text };
            else
                joined.Add(piece);
        }

        return joined;
    }
}
