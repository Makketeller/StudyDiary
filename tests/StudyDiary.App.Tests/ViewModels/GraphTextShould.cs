// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>Graphs in the text of an entry.</summary>
public class GraphTextShould
{
    [Theory]
    [InlineData("sin(x)/x", "x (rad)", "I/I₀")]
    [InlineData("|x|", "", "")]
    [InlineData("[x+1]*2", "a;b", "50 % of $U$")]
    [InlineData("x^2", "<t> & \"s\"", @"\alpha")]
    [InlineData("√(x)²", "a = b", "`code`")]
    [InlineData("2*x*3", "_x_", "~y~ %3B")]
    public void ComeBackAsTheyWere(string formula, string across, string up)
    {
        var graph = new Graph([formula, "x"], "-2π", "1/3", across, up);
        var text = $"Before {Formatting.GraphReference(graph)} after";

        var part = Assert.Single(MarkdownReader.Read(text).OfType<GraphPart>());
        var read = GraphText.Read(part.Code);

        Assert.Equal(graph.Formulas, read.Formulas);
        Assert.Equal(graph with { Formulas = read.Formulas }, read);
        Assert.Equal(GraphText.LabelOf(graph), part.Label);
        var place = Assert.Single(MarkdownReader.ImagesIn(text));
        Assert.Equal((ImageKind.Graph, part.Code, part.Label), (place.Kind, place.Name, place.Label));
        Assert.Equal(("Before ", " after"), (text[..place.Open], text[place.End..]));
    }

    [Fact]
    public void BeWrittenSoThatPeopleCanReadIt() =>
        Assert.Equal(
            "![Graph of sin(x)/x](<graph:y=sin(x)/x;from=-15;to=15;across=x (rad)>)",
            Formatting.GraphReference(new(["sin(x)/x"], "-15", "15", "x (rad)")));

    [Fact]
    public void StandBetweenTheWordsAroundThem() =>
        Assert.Collection(MarkdownReader.Read("Is it ![Graph of x](<graph:y=x>) or not?"),
            part => Assert.IsType<ProsePart>(part),
            part => Assert.Equal(new GraphPart("y=x", "Graph of x"), part),
            part => Assert.IsType<ProsePart>(part));

    [Fact]
    public void BeginWithTheUsualWidthWhenACodeLeavesItOut() =>
        Assert.Equal(("-10", "10", "", ""), GraphText.Read("y=x") is var read ? (read.From, read.To, read.Across, read.Up) : default);

    // From a later version of the app, or written by hand.
    [Fact]
    public void PassOverWhatTheyDoNotKnow()
    {
        var read = GraphText.Read("Y = x ;colour=red;;nonsense;y=x²;y=x³;y=4;to=3");

        Assert.Equal(["x", "x²", "x³"], read.Formulas);
        Assert.Equal("3", read.To);
    }

    [Theory]
    [InlineData("graph:", null)]
    [InlineData("graphs.png", null)]
    [InlineData(null, null)]
    [InlineData("GRAPH:y=x", "y=x")]
    public void KnowTheirOwnAddresses(string? address, string? code) => Assert.Equal(code, GraphText.CodeIn(address));

    [Fact]
    public void ChangeWhereverTheyAre()
    {
        var one = Formatting.GraphReference(new(["x"], "0", "1"));
        var other = Formatting.GraphReference(new(["x²"], "0", "1"));
        var molecule = Formatting.MoleculeReference("Ethanol", "CCO");
        var code = GraphText.CodeOf(new(["x"], "0", "1"));

        Assert.Equal(
            $"{other} {molecule}\n\n- {other}",
            Formatting.ChangeGraph($"{one} {molecule}\n\n- {one}", code, other));
    }

    [Fact]
    public void KeepTheFormulaOutOfWhatIsReadAloudWithOneCurve()
    {
        // The label is for the writing box alone: in review it could be the answer.
        var lines = MarkdownReader.Lines("Which function is this?\n\n![Graph of sin(x)](<graph:y=sin(x)>)").ToList();

        Assert.Equal("Which function is this?", string.Concat(Assert.Single(lines).Select(piece => piece.Text)));
    }
}
