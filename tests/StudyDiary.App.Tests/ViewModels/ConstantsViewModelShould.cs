// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class ConstantsViewModelShould
{
    private readonly ConstantsViewModel _constants = new();

    [Fact]
    public void ShowThemAllUnderTheirHeadings()
    {
        Assert.Equal("Everyday", _constants.Groups[0].Name);
        Assert.Equal(Constant.All, _constants.Groups.SelectMany(group => group.Constants).Select(row => row.Constant));
        Assert.Null(_constants.BestMatch);
    }

    [Theory]
    [InlineData("planck", "Planck constant")]
    [InlineData("Planck constant", "Planck constant")]
    [InlineData("light", "Speed of light")]
    [InlineData("speed of light", "Speed of light")]
    [InlineData("c", "Speed of light")]
    [InlineData("h", "Planck constant")]
    [InlineData("hbar", "Reduced Planck constant")]
    [InlineData("kB", "Boltzmann constant")]
    [InlineData("k_B", "Boltzmann constant")]
    [InlineData("e", "Elementary charge")]
    [InlineData("G", "Gravitational constant")]
    [InlineData("g", "Standard gravity")]
    [InlineData("electron mass", "Electron mass")]
    [InlineData("mass of the electron", "Electron mass")]
    [InlineData("me", "Electron mass")]
    [InlineData("What is the gas constant?", "Gas constant")]
    [InlineData("epsilon", "Vacuum permittivity")]
    [InlineData("quantum hall", "von Klitzing constant")]
    [InlineData("alpha", "Fine-structure constant")]
    [InlineData("planck ev", "Planck constant in eV")]
    [InlineData("fine structure", "Fine-structure constant")]
    public void PutTheBestMatchFirst(string words, string name)
    {
        _constants.Words = words;

        Assert.Equal(name, _constants.BestMatch?.Name);
    }

    [Fact]
    public void SayWhenThereIsNone()
    {
        _constants.Words = "zebra";

        Assert.True(_constants.FindsNothing);
        Assert.Null(_constants.BestMatch);

        _constants.Words = " ";
        Assert.False(_constants.FindsNothing);
    }

    [Fact]
    public void ShowFourDigitsOrAll()
    {
        _constants.Words = "planck";
        Assert.True(_constants.IsRounded);
        Assert.Equal(_constants.BestMatch!.Rounded, _constants.Groups[0].Constants[0].Latex);

        _constants.HasAllDigits = true;

        Assert.False(_constants.IsRounded);
        Assert.Equal(_constants.BestMatch!.Full, _constants.Groups[0].Constants[0].Latex);
    }

    [Fact]
    public void TakeThePlaceOfTheSymbols()
    {
        var panels = new WritingPanels();

        panels.Symbols.IsOpen = true;
        panels.Constants.IsOpen = true;
        Assert.False(panels.Symbols.IsOpen);

        panels.Symbols.IsOpen = true;
        Assert.False(panels.Constants.IsOpen);

        panels.Symbols.IsOpen = false;
        Assert.False(panels.Constants.IsOpen);
    }
}
