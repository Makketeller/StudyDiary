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
    public void ShowEverythingUntilSomethingIsLookedFor()
    {
        Assert.Equal(SymbolGroup.All, _symbols.Groups);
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

        Assert.Equal(["psi", "capital psi"], _symbols.Groups.Single().Symbols.Select(symbol => symbol.Name));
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
    public void SayWhenNothingIsFound()
    {
        _symbols.Words = "zebra";

        Assert.True(_symbols.FindsNothing);
        Assert.Null(_symbols.BestMatch);
    }

    [Fact]
    public void ShowEverythingAgainWhenTheSearchIsEmptied()
    {
        _symbols.Words = "zebra";
        _symbols.Words = " ";

        Assert.Equal(SymbolGroup.All, _symbols.Groups);
        Assert.False(_symbols.FindsNothing);
    }
}
