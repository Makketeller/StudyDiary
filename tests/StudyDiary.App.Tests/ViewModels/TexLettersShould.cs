// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class TexLettersShould
{
    private static string Read(string line)
    {
        var page = new PageWriter().Line(line, 50, 100);
        return page.Read().Read(new TextRange(0, line.Length));
    }

    [Theory]
    [InlineData("the di\u000Berence is de\u000Cned", "the difference is defined")]
    [InlineData("an e\u000Ecient \u000Dow of wa\u000Fes", "an efficient flow of waffles")]
    [InlineData("\u000Cne, and the rest is o\u000B", "fine, and the rest is off")]
    // From a font with letters for more languages.
    [InlineData("the di\u001Berence is de\u001Cned", "the difference is defined")]
    [InlineData("an e\u001Ecient \u001Dow of wa\u001Fes", "an efficient flow of waffles")]
    // Both have a sign at this number. The page's other letters tell which.
    [InlineData("de\u000Cned by Bj\u001Crn", "defined by Bjørn")]
    [InlineData("na\u007F\u0010ve and e\u000Ecient", "naive and efficient")]
    public void PutTheJoinedLettersBackIntoAWord(string line, string text) => Assert.Equal(text, Read(line));

    // A review of graphene on arXiv has its "c" where others have "fl".
    [Fact]
    public void TellACFromAnFlByHowOftenItComes() => Assert.Equal(
        "electronic coefficients can be defined: Dirac cones, a classic case",
        Read("ele\rtroni\r \roe\u001E\rients \ran be de\u001Cned: Dira\r \rones, a \rlassi\r \rase"));

    // The labels of a figure number their signs as they like, and may have a
    // tab or a line's end in them.
    [Theory]
    [InlineData("\u000B\u000C\u000E and 5\u000C", "and 5")]
    [InlineData("a \u000C b", "a b")]
    [InlineData("Quantum Hall\r", "Quantum Hall")]
    [InlineData("spin\tup", "spin up")]
    public void LeaveNumbersOutsideAWordAlone(string line, string text) => Assert.Equal(text, Read(line));

    [Fact]
    public void LetAWordBeFoundByAllItsLetters()
    {
        var page = new PageWriter().Line("it is de\u000Cned on a torus", 50, 100);

        Assert.Single(page.Read().Find("defined"));
    }

    [Theory]
    [InlineData("SUHBGQ+CMR10", '\u000B', '\uFB00')]
    [InlineData("CMBX12", '\u000C', '\uFB01')]
    [InlineData("ABCDEF+CMSSBX10", '\u001A', 'æ')]
    [InlineData("MSKEDZ+CMMI10", '\u000B', 'α')]
    [InlineData("MSKEDZ+CMMI10", '\u000F', 'ϵ')]
    [InlineData("CMMI7", '!', 'ω')]
    // A letter that has its name, and an accent.
    [InlineData("CMR10", 'a', 'a')]
    [InlineData("CMR10", '\u0013', '\u0013')]
    // Other fonts, with other signs at the same numbers.
    [InlineData("CMTT10", '\u000B', '\u000B')]
    [InlineData("CMCSC10", '\u000B', '\u000B')]
    [InlineData("CMSY10", '\u0014', '\u0014')]
    // Signs of formulas.
    [InlineData("KBAAAA+CMSY7", '0', '′')]
    [InlineData("OIEGKA+MSBM10", '~', 'ℏ')]
    [InlineData("LSYOAG+CMEX10", 'p', '√')]
    [InlineData("ArialMT", '\u000B', '\u000B')]
    public void KnowTheFontsOfTex(string font, char number, char letter) =>
        Assert.Equal(letter, TexLetters.Read(TexLetters.Of(font), number));
}
