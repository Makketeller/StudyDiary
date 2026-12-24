// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SymbolsViewModelShould
{
    private readonly SymbolsViewModel _symbols = new();

    [Fact]
    public void ShowTheEverydayOnesUntilSomethingIsLookedFor()
    {
        Assert.Equal(SymbolGroup.Everyday, _symbols.Groups);
        Assert.Null(_symbols.BestMatch);
    }

    [Theory]
    [InlineData("fraction", @"\frac{□}{□}")]
    [InlineData("frac", @"\frac{□}{□}")]
    [InlineData(@"\frac", @"\frac{□}{□}")]
    [InlineData("divide", @"\frac{□}{□}")]
    [InlineData("integral", @"\int_{□}^{□}")]
    [InlineData("DELTA", @"\delta")]
    [InlineData("Delta", @"\Delta")]
    [InlineData("delta", @"\delta")]
    [InlineData("equilibrium", "□ <=> □")]
    [InlineData("chemical formula", "□")]
    [InlineData("reaction", "□ -> □")]
    [InlineData("in", @"\in")]
    [InlineData("hbar", @"\hbar")]
    [InlineData("matrix", @"\begin{pmatrix} □ & □ \\ □ & □ \end{pmatrix}")]
    [InlineData("derivative partial", @"\frac{\partial □}{\partial □}")]
    [InlineData("equation system", @"\begin{cases} □ = □ \\ □ = □ \end{cases}")]
    [InlineData("system of equations", @"\begin{cases} □ = □ \\ □ = □ \end{cases}")]
    [InlineData("simultaneous equations", @"\begin{cases} □ = □ \\ □ = □ \end{cases}")]
    [InlineData("How do I write an equation system?", @"\begin{cases} □ = □ \\ □ = □ \end{cases}")]
    [InlineData("three equations", @"\begin{cases} □ = □ \\ □ = □ \\ □ = □ \end{cases}")]
    [InlineData("3x3 matrix", @"\begin{pmatrix} □ & □ & □ \\ □ & □ & □ \\ □ & □ & □ \end{pmatrix}")]
    [InlineData("n choose k", @"\binom{□}{□}")]
    [InlineData("x squared", @"□^{□}")]
    [InlineData("inverse of a matrix", @"□^{-1}")]
    [InlineData("the symbol for infinity", @"\infty")]
    [InlineData("less than or equal to", @"\leq")]
    [InlineData("there exists", @"\exists")]
    [InlineData("second derivative", @"\frac{d^2 □}{d □^2}")]
    public void PutTheBestMatchFirst(string words, string latex)
    {
        _symbols.Words = words;

        Assert.Equal(latex, _symbols.BestMatch?.Latex);
    }

    [Fact]
    public void NotFindAWordInTheMiddleOfAnother()
    {
        _symbols.Words = "psi";

        Assert.Equal(["psi", "capital psi", "slanted capital psi"], _symbols.Groups.Single().Symbols.Select(symbol => symbol.Name));
    }

    [Fact]
    public void FindWhatHasTheMostOfTheWords()
    {
        _symbols.Words = "zebra integral";

        Assert.Equal(@"\int_{□}^{□}", _symbols.BestMatch?.Latex);
    }

    [Fact]
    public void FindNothingForSmallWordsAlone()
    {
        _symbols.Words = "how do you";

        Assert.True(_symbols.FindsNothing);
    }

    [Fact]
    public void ShowTheRestWhenAsked()
    {
        _symbols.ShowsAll = true;
        Assert.Equal(SymbolGroup.All, _symbols.Groups);

        _symbols.ShowsAll = false;
        Assert.Equal(SymbolGroup.Everyday, _symbols.Groups);
    }

    [Theory]
    [InlineData("precedes", @"\prec")]
    [InlineData(@"\iff", @"\Leftrightarrow")]
    [InlineData("hydrogen bond", @"□\bond{...}□")]
    [InlineData("How do I write the oxidation state?", "□^{□}")]
    [InlineData("ksp", @"K_\mathrm{sp}")]
    [InlineData("catalyst solvent", "□ ->[□][□] □")]
    [InlineData("salt bridge", "□ | □ || □ | □")]
    [InlineData("feynman slash", @"\slashed{□}")]
    [InlineData("script capital L", @"\mathcal{L}")]
    [InlineData("fraktur small g", @"\mathfrak{g}")]
    [InlineData("augmented matrix", @"\left( \begin{array}{cc|c} □ & □ & □ \\ □ & □ & □ \end{array} \right)")]
    public void FindTheRestWithoutShowingThem(string words, string latex)
    {
        _symbols.Words = words;

        Assert.False(_symbols.ShowsAll);
        Assert.Equal(latex, _symbols.BestMatch?.Latex);
    }

    [Fact]
    public void FindEverydayChemistryFirstByItsHeading()
    {
        var everyday = SymbolGroup.Everyday.Single(group => group.Name == "Chemistry").Symbols;

        _symbols.Words = "chemistry";

        Assert.Equal(everyday, _symbols.Groups.Single().Symbols.Take(everyday.Count));
    }

    [Fact]
    public void ShowOnlyTheClosestOfVeryMany()
    {
        _symbols.Words = "a";

        var found = _symbols.Groups.Single();
        Assert.Equal(40, found.Symbols.Count);
        Assert.StartsWith("The 40 closest of ", found.Name, StringComparison.Ordinal);
    }

    [Fact]
    public void ShowTheClosestToADrawing()
    {
        _symbols.IsDrawing = true;
        Assert.Equal(SymbolGroup.Everyday, _symbols.Groups);

        // A plus with a line under it.
        _symbols.AddStroke([new(0.5, 0.2), new(0.5, 0.6)]);
        _symbols.AddStroke([new(0.3, 0.4), new(0.7, 0.4)]);
        _symbols.AddStroke([new(0.3, 0.8), new(0.7, 0.8)]);

        var found = _symbols.Groups.Single().Symbols;
        Assert.Equal(8, found.Count);
        Assert.Equal(@"\pm", found[0].Latex);
        Assert.False(_symbols.ShowsMoreButton);
    }

    [Fact]
    public void SayHowMuchDrawingKnowsOnceSomethingIsDrawn()
    {
        _symbols.IsDrawing = true;
        Assert.Equal("", _symbols.KnownByDrawing);

        _symbols.AddStroke([new(0.5, 0.2), new(0.5, 0.6)]);

        var all = SymbolGroup.All.Sum(group => group.Symbols.Count);
        Assert.Equal($"Drawing knows {SymbolDrawings.All.Symbols.Count()} of the {all} symbols.", _symbols.KnownByDrawing);
        Assert.True(SymbolDrawings.All.Symbols.Count() < all);
    }

    [Fact]
    public void LookAgainWhenAStrokeIsUndone()
    {
        _symbols.IsDrawing = true;
        _symbols.AddStroke([new(0.5, 0.2), new(0.5, 0.6)]);
        var before = _symbols.Groups.Single().Symbols;

        _symbols.AddStroke([new(0.3, 0.4), new(0.7, 0.4)]);
        _symbols.UndoStroke();
        Assert.Equal(before, _symbols.Groups.Single().Symbols);

        _symbols.UndoStroke();
        Assert.Equal(SymbolGroup.Everyday, _symbols.Groups);
    }

    [Fact]
    public void LookEitherForWordsOrForADrawing()
    {
        _symbols.Words = "alpha";
        _symbols.IsDrawing = true;
        Assert.Equal("", _symbols.Words);

        _symbols.AddStroke([new(0.5, 0.2), new(0.5, 0.6)]);
        _symbols.Words = "alpha";
        Assert.False(_symbols.IsDrawing);
        Assert.False(_symbols.HasStrokes);
        Assert.Equal(@"\alpha", _symbols.BestMatch?.Latex);
    }

    [Fact]
    public void SayWhenNothingIsFound()
    {
        _symbols.Words = "zebra";

        Assert.True(_symbols.FindsNothing);
        Assert.Null(_symbols.BestMatch);
    }

    [Fact]
    public void ShowTheEverydayOnesAgainWhenTheSearchIsEmptied()
    {
        _symbols.Words = "zebra";
        _symbols.Words = " ";

        Assert.Equal(SymbolGroup.Everyday, _symbols.Groups);
        Assert.False(_symbols.FindsNothing);
    }
}
