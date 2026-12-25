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
            part => Assert.Equal(new CodePart("def f():\n    pass", "python"), part));
    }

    [Theory]
    [InlineData("```\nx\n```", null)]
    [InlineData("    x", null)]
    [InlineData("```c#\nx\n```", "c#")]
    [InlineData("~~~ MATLAB\nx\n~~~", "MATLAB")]
    [InlineData("```python title=\"a\"\nx\n```", "python")]
    public void SayWhichLanguageCodeIsIn(string body, string? language) =>
        Assert.Equal([new CodePart("x", language)], MarkdownReader.Read(body));

    [Fact]
    public void ReadListsInsideLists()
    {
        var outer = Assert.IsType<ListPart>(Assert.Single(MarkdownReader.Read("3. three\n   - inner\n4. four")));

        Assert.Equal(["3.", "4."], outer.Items.Select(item => item.Mark));
        var inner = Assert.IsType<ListPart>(outer.Items[0].Parts[1]);
        Assert.Equal("•", Assert.Single(inner.Items).Mark);
    }

    [Theory]
    [InlineData("so $E = mc^2$ holds", "$E = mc^2$", "E = mc^2")]
    [InlineData("the $n$th level", "$n$", "n")]
    [InlineData("a 5$\\mu$m gap", "$\\mu$", "\\mu")]
    [InlineData("**bold $x$**", "$x$", "x")]
    [InlineData("$a_b*c$ and *d*", "$a_b*c$", "a_b*c")]
    [InlineData("it costs $5, not $x$", "$x$", "x")]
    [InlineData("\\$5 and $x$", "$x$", "x")]
    [InlineData("$\\text{\\$5}$", "$\\text{\\$5}$", "\\text{\\$5}")]
    [InlineData("so $$ x $$ holds", "$$ x $$", "x")]
    [InlineData("$\\ce{CO2 + C <=> 2CO}$", "$\\ce{CO2 + C <=> 2CO}$", "\\ce{CO2 + C <=> 2CO}")]
    public void FindAFormulaWithinALine(string body, string typed, string latex)
    {
        var formula = Assert.Single(Prose(body), piece => piece.Latex is not null);

        Assert.Equal((typed, latex), (formula.Text, formula.Latex));
    }

    [Theory]
    [InlineData("costs $5 and $6")]
    [InlineData("$5-$10")]
    [InlineData("US$5 or AU$6")]
    [InlineData("$HOME and $PATH")]
    [InlineData("$a\nb$")]
    [InlineData("$x")]
    [InlineData("$")]
    [InlineData("$$")]
    [InlineData("$$$$")]
    [InlineData("$$x")]
    [InlineData("$\\frac{1")]
    [InlineData("$x\\")]
    [InlineData("$$$x$$$")]
    [InlineData("$a$$b$")]
    [InlineData("$$\n$$")]
    public void LeaveOtherDollarSignsAsTheyWereTyped(string body) => Assert.Equal([new(body)], Prose(body));

    [Fact]
    public void LeaveADollarSignInCodeAlone() =>
        Assert.Equal([new("$x$", TextStyle.Code)], Prose("`$x$`"));

    [Theory]
    [InlineData("$$x$$", "x")]
    [InlineData("$$\nx\n$$", "x")]
    [InlineData("  $$\r\n  x\r\n  $$  \r\n", "x")]
    [InlineData("$$ \\begin{pmatrix}\n1 & 2 \\\\\n3 & 4\n\\end{pmatrix} $$", "\\begin{pmatrix}\n1 & 2 \\\\\n3 & 4\n\\end{pmatrix}")]
    [InlineData("$$\\begin{aligned}\na &= 1 \\\\\n- b &= 2\n# c\n\\end{aligned}$$", "\\begin{aligned}\na &= 1 \\\\\n- b &= 2\n# c\n\\end{aligned}")]
    public void FindAFormulaOnLinesOfItsOwn(string body, string latex) =>
        Assert.Equal(latex, Assert.IsType<FormulaPart>(Assert.Single(MarkdownReader.Read(body))).Latex);

    [Fact]
    public void KeepTheWordsAroundAFormulaOfItsOwn() =>
        Assert.Equal(
            ["before", "x", "after"],
            MarkdownReader.Read("before\n$$\nx\n$$\nafter").Select(part =>
                part is FormulaPart formula ? formula.Latex : ((ProsePart)part).Pieces[0].Text));

    [Fact]
    public void FindFormulasInListsAndQuotes()
    {
        var parts = MarkdownReader.Read("- item\n  $$\n  x\n  $$\n\n> $$\n> y\n> $$");

        var item = Assert.Single(Assert.IsType<ListPart>(parts[0]).Items);
        Assert.Equal(new FormulaPart("x", "$$\n  x\n  $$"), item.Parts[1]);
        Assert.Equal("y", Assert.IsType<FormulaPart>(Assert.Single(Assert.IsType<QuotePart>(parts[1]).Parts)).Latex);
    }

    // What the preview meets while a formula is being typed.
    [Theory]
    [InlineData("$$\n\\frac{1")]
    [InlineData("$$")]
    [InlineData("$$\nx\n$")]
    [InlineData("$$ \\begin{pmatrix}\n1")]
    [InlineData("> $$\nx")]
    [InlineData("- $$\nx\n$$")]
    public void NotLetAnUnfinishedFormulaTakeTheRest(string unfinished)
    {
        var parts = MarkdownReader.Read(unfinished + "\n\n## Next\n\n$$y$$");

        Assert.Equal("Next", Assert.IsType<HeadingPart>(parts[^2]).Pieces[0].Text);
        Assert.Equal("y", Assert.IsType<FormulaPart>(parts[^1]).Latex);
        Assert.Contains("$$", string.Concat(MarkdownReader.Lines(unfinished).Select(TextOf)));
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

    // On a thread with a small stack, as a window's is on Windows. A full one
    // would end the whole test run, not only this test.
    [Theory]
    [InlineData("*a ", "b*")]
    [InlineData("**a ", "b**")]
    [InlineData("*a **b ", "c** d*")]
    public void StillShowWordsStyledTooDeepToRead(string open, string close)
    {
        var body = string.Concat(Enumerable.Repeat(open, 2_000)) + "deep " + string.Concat(Enumerable.Repeat(close, 2_000));
        var shown = "";

        var small = new Thread(() => shown = string.Concat(MarkdownReader.AllWords(body).Select(piece => piece.Text)), 512 * 1024);
        small.Start();
        small.Join();

        Assert.Contains("deep", shown);
    }

    [Fact]
    public void GiveTheLinesWithoutTheirMarks()
    {
        Assert.Equal(
            ["Why", "a bold word", "one", "two", "x = 1"],
            MarkdownReader.Lines("# Why\n\na **bold** word\n\n- one\n- [two](https://example.org)\n\n---\n```\nx = 1\n```").Select(TextOf));
    }

    [Fact]
    public void KeepTheFormulasAndStylesInALine()
    {
        var line = Assert.Single(MarkdownReader.Lines("  *For* $T \\ll T_F$ \n \n"));

        Assert.Equal(
            [new("For", TextStyle.Italic), new(" "), new("$T \\ll T_F$", Latex: "T \\ll T_F")], line);
    }

    [Fact]
    public void GiveAFormulaOnItsOwnALineOfItsOwn()
    {
        var lines = MarkdownReader.Lines("before\n\n$$\nx\n+ y\n$$\n\nafter").ToList();

        Assert.Equal(["before", "$$ x + y $$", "after"], lines.Select(TextOf));
        Assert.Equal("x\n+ y", Assert.Single(lines[1]).Latex);
    }

    [Theory]
    [InlineData("# On $E$\nmore", "On $E$")]
    [InlineData("---", "---")]
    public void GiveTheFirstLineInPlainWords(string text, string line) =>
        Assert.Equal(line, MarkdownReader.PlainFirstLine(text));

    private static string TextOf(ImmutableArray<TextPiece> line) => string.Concat(line.Select(piece => piece.Text));

    // What the preview keeps while something else is being typed.
    [Theory]
    [InlineData("a **b** $c$", "a **b** $d$")]
    [InlineData("# a", "## a")]
    [InlineData("- a\n- b", "- a\n- c")]
    [InlineData("- a\n- b", "- a")]
    [InlineData("- a", "1. a")]
    [InlineData("> a", "> b")]
    [InlineData("$$x$$", "$$y$$")]
    [InlineData("```\na\n```", "```\nb\n```")]
    [InlineData("```\na\n```", "```python\na\n```")]
    public void KnowWhichPartsSayTheSame(string body, string other)
    {
        var part = Assert.Single(MarkdownReader.Read(body));

        Assert.True(part.IsSameAs(Assert.Single(MarkdownReader.Read(body))));
        Assert.False(part.IsSameAs(Assert.Single(MarkdownReader.Read(other))));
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
    public void KeepAFormulaInAnImagesLabelAsTyped() =>
        Assert.Equal([new ImagePart(Image, "$E$ over $k$")], MarkdownReader.Read($"![$E$ over $k$]({Image})"));

    [Fact]
    public void LeaveImagesOutOfTheLinesWhenThereIsAFormula() =>
        Assert.Equal(["$$E = mc^2$$"], MarkdownReader.Lines($"![plot.png]({Image})\n\n$$E = mc^2$$").Select(TextOf));

    [Fact]
    public void LeaveImagesOutOfTheLinesWhenThereAreWords() =>
        Assert.Equal(["What is this?"], MarkdownReader.Lines($"What is this?\n![plot.png]({Image})").Select(TextOf));

    [Fact]
    public void ListOnlyImagesByTheirLabels() =>
        Assert.Equal(["plot.png", "Image"], MarkdownReader.Lines($"![plot.png]({Image})\n![]({Image})").Select(TextOf));

    [Fact]
    public void ReadWhichPartsOfAnImageAreHidden()
    {
        var image = Assert.IsType<ImagePart>(Assert.Single(MarkdownReader.Read($"![p]({Image} \"hidden: 1 2 3 4, 5 6 7 8\")")));

        Assert.Equal([new HiddenPart(1, 2, 3, 4), new HiddenPart(5, 6, 7, 8)], image.Hidden);
    }

    [Fact]
    public void TellImagesWithOtherPartsHiddenApart()
    {
        var (one, same, other) = (Hiding("1 2 3 4"), Hiding("1 2 3 4"), Hiding("1 2 3 5"));

        Assert.True(one.IsSameAs(same));
        Assert.False(one.IsSameAs(other));

        TextBlockPart Hiding(string part) => MarkdownReader.Read($"![p]({Image} \"hidden: {part}\")")[0];
    }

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
            if (joined.Count > 0 && joined[^1] is var last && last.Latex is null
                && last with { Text = "" } == piece with { Text = "" })
                joined[^1] = last with { Text = last.Text + piece.Text };
            else
                joined.Add(piece);
        }

        return joined;
    }
}
