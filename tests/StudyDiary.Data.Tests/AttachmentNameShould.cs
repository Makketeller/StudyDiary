// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class AttachmentNameShould
{
    [Theory]
    [InlineData("a3f2c9d1b07e.png", true)]
    [InlineData("a3f2c9d1b07e.jpg", true)]
    [InlineData("a3f2c9d1b07e.exe", false)]
    [InlineData("a3f2c9d1.png", false)]
    [InlineData("A3F2C9D1B07E.png", false)]
    [InlineData("a3f2c9d1b07e.png\n", false)]
    [InlineData("folder/a3f2c9d1b07e.png", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void BeToldFromAnyOther(string? text, bool isOne) =>
        Assert.Equal(isOne, AttachmentName.IsOne(text));

    [Fact]
    public void BeFoundInATextOnceEach() =>
        Assert.Equal(
            ["a3f2c9d1b07e.png", "000000000000.gif"],
            AttachmentName.In("![a](a3f2c9d1b07e.png) ![b](000000000000.gif)\n![a](a3f2c9d1b07e.png) 1a3f2c9d1b07e.png"));

    [Fact]
    public void BeExchangedWhereverItStands() =>
        Assert.Equal(
            "![a](111111111111.png) and ![b](000000000000.gif)",
            AttachmentName.Replace(
                "![a](a3f2c9d1b07e.png) and ![b](000000000000.gif)",
                new Dictionary<string, string> { ["a3f2c9d1b07e.png"] = "111111111111.png" }));

    [Fact]
    public void LeaveOnlyTheLabelWhereWordsAreWanted() =>
        Assert.Equal("a and b", AttachmentName.WithoutReferences(
            "![a](a3f2c9d1b07e.png) and ![b](000000000000.gif \"hidden: 1 2 3 4\")"));

    // Or the name of an exported file would begin with a molecule's code.
    [Theory]
    [InlineData("What is ![Toluene](smiles:Cc1ccccc1)?", "What is Toluene?")]
    [InlineData("![Aspirin](smiles:CC(=O)Oc1ccccc1C(=O)O) and (more)", "Aspirin and (more)")]
    [InlineData("![1](smiles:C(C(C)C)N) ![2](smiles:C/C=C\\\\C)", "1 2")]
    [InlineData("![Odd](smiles:C(C)", "![Odd](smiles:C(C)")]
    public void LeaveOnlyTheLabelOfAMoleculeToo(string text, string expected) =>
        Assert.Equal(expected, AttachmentName.WithoutReferences(text));

    [Theory]
    [InlineData("Is ![Graph of sin(x)/x](<graph:y=sin(x)/x;from=-15;to=15>) even?", "Is Graph of sin(x)/x even?")]
    [InlineData("![Graph of |x|](<graph:y=|x|;across=x (m)>)", "Graph of |x|")]
    [InlineData("![Graph of 2\\*x\\*sin(x)](<graph:y=2*x*sin(x)>)", "Graph of 2*x*sin(x)")]
    [InlineData("![Odd](<graph:y=x)", "![Odd](<graph:y=x)")]
    public void LeaveOnlyTheLabelOfAGraphToo(string text, string expected) =>
        Assert.Equal(expected, AttachmentName.WithoutReferences(text));

    [Theory]
    [InlineData("![Screenshot](a3f2c9d1b07e.png)", true)]
    [InlineData("![A \\[odd\\] label](a3f2c9d1b07e.png)", true)]
    [InlineData("![Hidden](a3f2c9d1b07e.png \"hidden: 1 2 3 4\")", true)]
    [InlineData("See ![Screenshot](a3f2c9d1b07e.png)", false)]
    [InlineData("![One](a3f2c9d1b07e.png)![Two](b3f2c9d1b07e.png)", false)]
    [InlineData("a3f2c9d1b07e.png", false)]
    [InlineData("", false)]
    public void TellALineThatStandsForAnImage(string line, bool isReference) =>
        Assert.Equal(isReference, AttachmentName.IsReference(line));
}
