// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class FormulaReaderShould
{
    // What an entry is promised to draw. A new version of the library that
    // cannot must fail here (DESIGN §9).
    [Theory]
    [InlineData(@"E = mc^2")]
    [InlineData(@"\frac{\partial \psi}{\partial t} = -\frac{i}{\hbar} \hat{H} \psi")]
    [InlineData(@"\begin{pmatrix} 1 & 2 \\ 3 & 4 \end{pmatrix}")]
    [InlineData(@"\int_0^\infty e^{-x^2} \, dx = \frac{\sqrt{\pi}}{2}")]
    [InlineData(@"\begin{aligned} a &= 1 \\ b &= 2 \end{aligned}")]
    [InlineData(@"\begin{cases} 1 & x > 0 \\ 0 & \text{otherwise} \end{cases}")]
    [InlineData(@"\langle \phi | \psi \rangle \in \mathbb{C}")]
    [InlineData(@"\text{på svenska}")]
    [InlineData(@"\ce{H2SO4}")]
    [InlineData(@"\ce{CO2 + C <=> 2CO}")]
    [InlineData(@"\ce{SO4^2- + Ba^2+ -> BaSO4 v}")]
    [InlineData(@"\ce{^{227}_{90}Th+}")]
    [InlineData(@"\ce{A ->[H2O][\Delta] B}")]
    [InlineData(@"\pu{1.2e3 kJ/mol}")]
    public void ReadMathsAndChemistry(string latex)
    {
        foreach (var isOnItsOwn in new[] { true, false })
        {
            var reading = FormulaReader.Read(latex, isOnItsOwn);

            Assert.Null(reading.Problem);
            Assert.NotEmpty(reading.Layout!.Items);
        }
    }

    // As every matrix is while it is being filled in.
    [Theory]
    [InlineData(@"\begin{pmatrix} 1 & 0 \\ 7 & \end{pmatrix}", @"\begin{pmatrix} 1 & 0 \\ 7 & 1 \end{pmatrix}")]
    [InlineData(@"\begin{cases} 1 & 0 \\ 7 &\end{cases}", @"\begin{cases} 1 & 0 \\ 7 & 1 \end{cases}")]
    public void KeepARowWhoseLastPlaceIsEmpty(string latex, string filled)
    {
        var layout = FormulaReader.Read(latex, isOnItsOwn: true).Layout!;
        var whole = FormulaReader.Read(filled, isOnItsOwn: true).Layout!;

        Assert.Equal(whole.TotalHeight, layout.TotalHeight, 0.01);
        Assert.Equal(whole.Items.Count() - 1, layout.Items.Count());
    }

    [Fact]
    public void SetAFormulaWithinALineSmaller()
    {
        double Height(bool isOnItsOwn) => FormulaReader.Read(@"\sum_{i=0}^n \frac{1}{i}", isOnItsOwn).Layout!.TotalHeight;

        Assert.True(Height(isOnItsOwn: false) < Height(isOnItsOwn: true));
    }

    [Theory]
    [InlineData(@"\frac{1", "Unexpected end of input in a macro argument")]
    [InlineData(@"\foo", @"Undefined control sequence: \foo")]
    [InlineData(@"\def\a{\a\a}\a", "Too many expansions")]
    public void SayWhatIsWrong(string latex, string problem)
    {
        var reading = FormulaReader.Read(latex, isOnItsOwn: true);

        Assert.Null(reading.Layout);
        Assert.StartsWith(problem, reading.Problem);
    }

    // The library is native code, where running out of stack would end the app.
    [Theory]
    [InlineData("{", "}")]
    [InlineData(@"\sqrt{", "}")]
    [InlineData(@"\left(", @"\right)")]
    [InlineData(@"\begin{matrix}", @"\end{matrix}")]
    public void RefuseWhatIsNestedTooDeep(string open, string close)
    {
        var latex = string.Concat(Enumerable.Repeat(open, 10_000)) + "x" + string.Concat(Enumerable.Repeat(close, 10_000));

        Assert.NotNull(FormulaReader.Read(latex, isOnItsOwn: true).Problem);
    }

    // Text can hold half a letter after a careless paste.
    [Fact]
    public void RefuseWhatIsNoText()
    {
        Assert.NotNull(FormulaReader.Read("a" + '\0', isOnItsOwn: false).Problem);
        Assert.NotNull(FormulaReader.Read("a" + '\ud83d', isOnItsOwn: false).Problem);
    }
}
