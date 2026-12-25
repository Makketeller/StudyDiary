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

public class FormulaInTextShould
{
    // "^" and "_" set the next letter small, above the line or below it. "~" is
    // a space the engine made up. A root's bar reaches as far as it is told.
    private static ImmutableArray<PageLetter> Set(string text, int underTheBar = 0)
    {
        var letters = ImmutableArray.CreateBuilder<PageLetter>();
        var (left, above) = (50.0, 0.0);
        foreach (var letter in text)
        {
            if (letter is '^' or '_')
            {
                above = letter == '^' ? 3 : -1.5;
                continue;
            }

            if (letter == '~')
            {
                letters.Add(new(' ', default, 0));
                continue;
            }

            var size = above == 0 ? 10 : 7;
            var box = new PageRect(left, 108 - above - 0.8 * size, left + size / 2.0, 108 - above + 0.2 * size);
            var bar = box with { Right = box.Right + 5 * underTheBar };
            letters.Add(new(letter, box, 108 - above, Ink: letter == '√' ? bar : null));
            (left, above) = (box.Right, 0);
        }

        return letters.ToImmutable();
    }

    private static string Read(ImmutableArray<PageLetter> letters) =>
        new PageText(letters).Read(new TextRange(0, letters.Length));

    [Theory]
    [InlineData("the area is m^2 here", "the area is m² here")]
    [InlineData("a film of Bi_2Se_3 on top", "a film of Bi₂Se₃ on top")]
    [InlineData("made of Bi_1_−_xSb_x here", "made of Bi₁₋ₓSbₓ here")]
    [InlineData("up to 10^−^2^1 of it", "up to 10⁻²¹ of it")]
    // The step up is taken for a space by the engine.
    [InlineData("the size |q|~^2 of it", "the size |q|² of it")]
    public void WriteSmallSignsAsSmall(string line, string text) => Assert.Equal(text, Read(Set(line)));

    [Theory]
    // There is no small "F", and half of an index would be worse than none.
    [InlineData("the speed v_F is", "the speed vF is")]
    [InlineData("the energy E_k_F is", "the energy EkF is")]
    [InlineData("where S_s_i_t_e is", "where Ssite is")]
    // It points from the word after it.
    [InlineData("in Germany ^1^8Pisa and", "in Germany 18Pisa and")]
    public void LeaveWhatItCannotWriteWell(string line, string text) => Assert.Equal(text, Read(Set(line)));

    // Such as beside a figure: no letter is lower than the word it is in.
    [Fact]
    public void LeaveWordsSetAtAnAngle()
    {
        var letters = "process".Select((letter, i) => new PageLetter(
            letter, new PageRect(50 + 4 * i, 100 - 2 * i, 55 + 4 * i, (i % 2 == 0 ? 110 : 107) - 2 * i), 108 - 2 * i));

        Assert.Equal("process", Read([.. letters]));
    }

    [Theory]
    [InlineData("gap √|q|^2+m^2 is", 7, "gap √(|q|²+m²) is")]
    [InlineData("gap √~|q|+m is", 4, "gap √(|q|+)m is")]
    [InlineData("half of √2 is", 1, "half of √2 is")]
    [InlineData("over √~d_k is", 2, "over √dₖ is")]
    // Without a bar that was found, nothing says how far it reaches.
    [InlineData("gap √|q|+m is", 0, "gap √|q|+m is")]
    public void PutBracketsAroundWhatIsUnderARoot(string line, int under, string text) =>
        Assert.Equal(text, Read(Set(line, under)));

    [Fact]
    public void LetWordsBeFoundAsTheyAreTyped()
    {
        var text = new PageText(Set("a film of Bi_2Se_3 on top"));

        Assert.Single(text.Find("Bi2Se3"));
        Assert.Contains("Bi2Se3", text.Words, StringComparison.Ordinal);
    }

    // Its font can say that it is far higher than the line.
    [Fact]
    public void KeepTheLinesAroundARootApartAndTogether()
    {
        var page = new PageWriter()
            .Line("where m is a mass. The dispersion E =", 50, 100)
            .Part("±", 50, 112).Line("", 55, 112)
            .Line("√", 55, 104, size: 24)
            .Line("q + m has an energy gap 2m. Note", 67, 112)
            .Line("that this symmetry requires the point", 50, 124)
            .Line("to have a mass with the same sign.", 50, 136);

        var text = page.Read();
        var paragraph = text.ParagraphAt(page.IndexOf("energy"));

        Assert.StartsWith("where m is a mass.", text.Read(paragraph), StringComparison.Ordinal);
        Assert.EndsWith("with the same sign.", text.Read(paragraph), StringComparison.Ordinal);
        Assert.Equal(4, text.PlacesOf(paragraph).Length);
    }
}
