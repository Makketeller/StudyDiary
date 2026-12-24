// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

// In these texts [ and ] are the ends of the selection, and | is the cursor.
public class FormattingShould
{
    [Theory]
    [InlineData("a [word] here", "a **[word]** here")]
    [InlineData("a **[word]** here", "a [word] here")]
    [InlineData("a [**word**] here", "a [word] here")]
    [InlineData("a[ word ]here", "a[ **word** ]here")]
    [InlineData("a *[word]* here", "a ***[word]*** here")]
    [InlineData("a ***[word]*** here", "a *[word]* here")]
    [InlineData("a | here", "a **|** here")]
    [InlineData("a **|** here", "a | here")]
    [InlineData("|", "**|**")]
    public void MakeWordsBoldAndBack(string before, string after) =>
        AssertMakes(before, after, Formatting.Bold);

    [Theory]
    [InlineData("a [word] here", "a *[word]* here")]
    [InlineData("a *[word]* here", "a [word] here")]
    [InlineData("a **[word]** here", "a ***[word]*** here")]
    [InlineData("a ***[word]*** here", "a **[word]** here")]
    public void MakeWordsItalicAndBack(string before, string after) =>
        AssertMakes(before, after, Formatting.Italic);

    [Theory]
    [InlineData("a [word] here", "a `[word]` here")]
    [InlineData("a `[word]` here", "a [word] here")]
    public void MakeWordsCodeAndBack(string before, string after) =>
        AssertMakes(before, after, Formatting.Code);

    [Theory]
    [InlineData("[one\n\ntwo]", "**[one**\n\n**two]**")]
    [InlineData("[one\r\ntwo]", "**[one**\r\n**two]**")]
    [InlineData("[- one\n- two]", "[- **one**\n- **two]**")]
    [InlineData("[# one]", "[# **one]**")]
    [InlineData("[**one**\ntwo]", "[**one**\n**two]**")]
    [InlineData("[**one**\n**two**]", "[one\ntwo]")]
    public void MarkEachLineByItself(string before, string after) =>
        AssertMakes(before, after, Formatting.Bold);

    [Theory]
    [InlineData("[ ]")]
    [InlineData("a[\n\n]b")]
    public void LeaveEmptySpaceAlone(string text) => AssertMakes(text, text, Formatting.Bold);

    [Theory]
    [InlineData("see [this page] now", "see [this page](|) now")]
    [InlineData("see [this ]now", "see [this](|) now")]
    [InlineData("see [https://example.org] now", "see [|](https://example.org) now")]
    [InlineData("see [www.example.org] now", "see [|](www.example.org) now")]
    [InlineData("see | now", "see [|]() now")]
    public void AskForTheHalfOfALinkThatIsMissing(string before, string after)
    {
        // Links have brackets of their own, so only | is read in the result.
        var made = Formatting.Link(Read(before));

        Assert.Equal(after.Replace("|", ""), made.Text);
        Assert.Equal(after.IndexOf('|'), made.Start);
        Assert.Equal(made.Start, made.End);
    }

    [Theory]
    [InlineData("wo|rd", "# wo|rd")]
    [InlineData("# wo|rd", "## wo|rd")]
    [InlineData("## wo|rd", "### wo|rd")]
    [InlineData("### wo|rd", "wo|rd")]
    [InlineData("|word", "# |word")]
    [InlineData("a\nwo|rd\nb", "a\n# wo|rd\nb")]
    [InlineData("- wo|rd", "# wo|rd")]
    [InlineData("#nohead|ing", "# #nohead|ing")]
    public void MakeAHeadingSmallerAtEachPress(string before, string after) =>
        AssertMakes(before, after, Formatting.Heading);

    [Theory]
    [InlineData("|", "- |")]
    [InlineData("- |", "|")]
    [InlineData("[one\ntwo]", "- [one\n- two]")]
    [InlineData("[one\n\ntwo]", "- [one\n\n- two]")]
    [InlineData("- [one\n- two]", "[one\ntwo]")]
    [InlineData("[1. one\n2. two]", "- [one\n- two]")]
    [InlineData("  on|e", "  - on|e")]
    [InlineData("[one\n]two", "- [one\n]\ntwo")]
    [InlineData("on|e\r\ntwo", "- on|e\r\n\r\ntwo")]
    [InlineData("on|e\n- two", "- on|e\n- two")]
    [InlineData("*on|e*", "- *on|e*")]
    public void MakeABulletListAndBack(string before, string after) =>
        AssertMakes(before, after, Formatting.BulletList);

    [Theory]
    [InlineData("[one\ntwo]", "1. [one\n2. two]")]
    [InlineData("1. [one\n2. two]", "[one\ntwo]")]
    [InlineData("[- one\n- two]", "1. [one\n2. two]")]
    [InlineData("[one\n\ntwo]", "1. [one\n\n2. two]")]
    public void NumberAListFromOne(string before, string after) =>
        AssertMakes(before, after, Formatting.NumberedList);

    [Theory]
    [InlineData("|", "```\n|\n```")]
    [InlineData("a\n[b\nc]\nd", "a\n```\n[b\nc]\n```\nd")]
    [InlineData("a\r\n[b\r\nc]", "a\r\n```\r\n[b\r\nc]\r\n```")]
    [InlineData("a\n```\n[b\nc]\n```\nd", "a\n[b\nc]\nd")]
    [InlineData("```\nb|\n```", "b|")]
    [InlineData("[```\nb\n```]", "````\n[```\nb\n```]\n````")]
    [InlineData("```matlab\na\nb|\nc\n```\nd", "a\nb|\nc\nd")]
    public void FenceWholeLinesAsCodeAndBack(string before, string after) =>
        AssertMakes(before, after, Formatting.Code);

    [Fact]
    public void QuoteEachParagraph() =>
        Assert.Equal("> One.\n>\n> Two.", Formatting.Quote("One.\n\nTwo."));

    // A paper is full of signs that markdown would take for its own.
    [Theory]
    [InlineData("a * b * c, x_1 and x_2")]
    [InlineData("**bold** and `code` and [a](b) and ![a](b.png)")]
    [InlineData("# 4 samples")]
    [InlineData("- 40 to + 85 degrees")]
    [InlineData("+ 85 degrees")]
    [InlineData("1. The first")]
    [InlineData("2024) was the year")]
    [InlineData("> 5 percent")]
    [InlineData("= 3")]
    [InlineData("--- and ***")]
    [InlineData("| a | b |")]
    [InlineData("costs $5 and $6")]
    [InlineData("$x^2$ and $$y$$ and \\(z\\)")]
    [InlineData("a\\b and \\* and &amp; and <b>")]
    [InlineData("http://example.org/a_b_c")]
    [InlineData("~~~")]
    [InlineData("```")]
    [InlineData("a line that ends in a backslash\\")]
    public void QuoteWordsSoThatTheyReadAsTheyDid(string words)
    {
        var quote = Assert.IsType<QuotePart>(Assert.Single(MarkdownReader.Read(Formatting.Quote(words))));

        var prose = Assert.IsType<ProsePart>(Assert.Single(quote.Parts));
        Assert.Equal(words, string.Concat(prose.Pieces.Select(piece => piece.Text)));
        Assert.All(prose.Pieces, piece => Assert.Equal((TextStyle.Plain, null), (piece.Style, piece.Latex)));
    }

    [Theory]
    [InlineData("|", "```python\n|\n```")]
    [InlineData("a\n[b\nc]", "a\n```python\n[b\nc]\n```")]
    [InlineData("a |b", "```python\na |b\n```")]
    // In a block, its language changes, wherever in the block the cursor is.
    [InlineData("```\na\nb|\nc\n```", "```python\na\nb|\nc\n```")]
    [InlineData("```matlab x\n[a]\n```", "```python\n[a]\n```")]
    [InlineData("```|\na\n```", "```python|\na\n```")]
    [InlineData("```c#\r\na|", "```python\r\na|")]
    // The language it has already is taken back, and the block with it.
    [InlineData("a\n```Python\nb|\nc\n```\nd", "a\nb|\nc\nd")]
    [InlineData("```python\r\n|\r\n```", "|")]
    [InlineData("```python\na|", "a|")]
    [InlineData("```python|\n```", "|")]
    // Next to a block is not in it.
    [InlineData("```c#\na\n```\n|", "```c#\na\n```\n```python\n|\n```")]
    public void MakeABlockInALanguage(string before, string after) =>
        AssertMakes(before, after, text => Formatting.CodeBlock(text, "python"));

    [Theory]
    [InlineData("a|", null)]
    [InlineData("```\na|\n```", "")]
    [InlineData("````c# x\n```\na|\n```\n````", "c#")]
    [InlineData("```a``` b\nc|", null)]
    [InlineData("```c#\na\n```\nb|\n```r\nc\n```", null)]
    [InlineData("[```c#\na\n```]", null)]
    public void KnowTheLanguageOfTheBlock(string marked, string? language) =>
        Assert.Equal(language, Formatting.BlockLanguage(Read(marked)));

    private static void AssertMakes(
        string before, string after, Func<SelectedText, SelectedText> format) =>
        Assert.Equal(Read(after), format(Read(before)));

    private static SelectedText Read(string marked)
    {
        var cursor = marked.IndexOf('|');
        if (cursor >= 0)
            return new(marked.Remove(cursor, 1), cursor, cursor);

        var start = marked.IndexOf('[');
        var end = marked.IndexOf(']') - 1;
        return new(marked.Replace("[", "").Replace("]", ""), start, end);
    }

    // Hidden parts of a figure

    private const string Image = "a3f2c9d1b07e.png";

    [Theory]
    [InlineData($"See ![a [b] c]({Image}) here", $"See ![a [b] c]({Image} \"hidden: 1 2 3 4\") here")]
    [InlineData($"![p]({Image} \"hidden: 9 9 9 9\")", $"![p]({Image} \"hidden: 1 2 3 4\")")]
    [InlineData($"![p](  {Image}  )", $"![p](  {Image} \"hidden: 1 2 3 4\")")]
    [InlineData($"![p](<{Image}>)", $"![p](<{Image}> \"hidden: 1 2 3 4\")")]
    [InlineData($"- ![p]({Image})\r\n- ![q]({Image})", $"- ![p]({Image} \"hidden: 1 2 3 4\")\r\n- ![q]({Image} \"hidden: 1 2 3 4\")")]
    [InlineData($"![p](000000000000.png) `![p]({Image})`", $"![p](000000000000.png) `![p]({Image})`")]
    [InlineData($"![p][1]\n\n[1]: {Image}", $"![p][1]\n\n[1]: {Image}")]
    public void HidePartsOfOneImageAndChangeNothingElse(string text, string expected) =>
        Assert.Equal(expected, Formatting.HideParts(text, Image, [new HiddenPart(1, 2, 3, 4)]));

    [Theory]
    [InlineData("Which?", $"![p]({Image})", $"Which?\n\n![p]({Image})", "")]
    [InlineData("", $"One.\n\n![p]({Image})\n\nTwo.", $"![p]({Image})", "One.\n\nTwo.")]
    [InlineData("Which?\n", $"![p]({Image})\nTwo.", $"Which?\n\n![p]({Image})", "Two.")]
    [InlineData("Which?", $"One.\r\n\r\n![p]({Image})\r\n", $"Which?\n\n![p]({Image})", "One.")]
    [InlineData("Which?", $"See ![p]({Image}) here.", $"Which?\n\n![p]({Image})", "See  here.")]
    [InlineData("Which?", $"![p]({Image})\n\n![q]({Image})", $"Which?\n\n![p]({Image})", "")]
    [InlineData($"Which? ![p]({Image})", $"![p]({Image})", $"Which? ![p]({Image})", $"![p]({Image})")]
    [InlineData("Which?", "![p](000000000000.png)", "Which?", "![p](000000000000.png)")]
    public void MoveAnImageFromTheAnswerToTheQuestion(
        string question, string answer, string expectedQuestion, string expectedAnswer) =>
        Assert.Equal((expectedQuestion, expectedAnswer), Formatting.MoveToQuestion(question, answer, Image));

    [Fact]
    public void LeaveNoTraceOfPartsThatAreHiddenNoMore() =>
        Assert.Equal($"![p]({Image})", Formatting.HideParts($"![p]({Image} \"hidden: 9 9 9 9\")", Image, []));
}
