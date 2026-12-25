// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

// In these texts « and » are the ends of the selection, and ¦ is the cursor:
// the brackets and bars of FormattingShould mean something in LaTeX.
public class FormulaWritingShould
{
    [Theory]
    [InlineData("a ¦ b", "fraction", @"a $\frac{¦}{}$ b")]
    [InlineData("", "alpha", @"$\alpha¦$")]
    [InlineData("a ¦", "formula", @"a $\ce{¦}$")]
    [InlineData("a ¦", "equilibrium", @"a $\ce{¦ <=> }$")]
    public void AddTheDollarSignsThatAreMissing(string before, string name, string after) =>
        AssertInserts(before, name, after);

    [Theory]
    [InlineData(@"$\frac{¦}{}$", "alpha", @"$\frac{\alpha¦}{}$")]
    [InlineData(@"$\alpha¦$", "beta", @"$\alpha\beta¦$")]
    [InlineData(@"$x$¦", "beta", @"$x\beta¦$")]
    [InlineData(@"¦$x$", "beta", @"$\beta ¦x$")]
    [InlineData(@"$$x ¦$$", "beta", @"$$x \beta¦$$")]
    [InlineData("$$\nx = ¦\n$$", "root", "$$\nx = \\sqrt{¦}\n$$")]
    [InlineData("- $x¦$\n- b", "beta", "- $x\\beta¦$\n- b")]
    [InlineData("> a\n> $x¦$", "beta", "> a\n> $x\\beta¦$")]
    [InlineData("a\r\nb $x¦$", "beta", "a\r\nb $x\\beta¦$")]
    [InlineData("**a** *b $x¦$*", "beta", @"**a** *b $x\beta¦$*")]
    public void WriteInTheFormulaTheCursorIsIn(string before, string name, string after) =>
        AssertInserts(before, name, after);

    [Theory]
    [InlineData("the $¦")]
    [InlineData("$E = ¦")]
    [InlineData("$2¦")]
    [InlineData("$2x + ¦")]
    [InlineData("$a$ and $b = ¦")]
    [InlineData("$$a = ¦")]
    [InlineData("$$\na = ¦")]
    [InlineData("$x + ¦$")]
    public void GoOnWithAFormulaThatIsOnlyBegun(string text) =>
        AssertInserts(text, "h-bar", text.Replace("¦", @"\hbar¦"));

    [Theory]
    [InlineData("costs $5 and ¦", @"costs $5 and $\hbar¦$")]
    [InlineData("costs $5 ¦", @"costs $5 $\hbar¦$")]
    [InlineData("costs 5$ ¦", @"costs 5$ $\hbar¦$")]
    [InlineData("costs 5$¦", @"costs 5$ $\hbar¦$")]
    [InlineData(@"costs \$5¦", @"costs \$5$\hbar¦$")]
    [InlineData("`$HOME` ¦", @"`$HOME` $\hbar¦$")]
    [InlineData("$a\n¦", "$a\n$\\hbar¦$")]
    [InlineData("$$a\n\n¦", "$$a\n\n$\\hbar¦$")]
    public void LeaveOtherDollarSignsAlone(string before, string after) => AssertInserts(before, "h-bar", after);

    // "$…$2" and "$…$$" would be no formulas.
    [Theory]
    [InlineData("¦2", @"$\alpha¦$ 2")]
    [InlineData("¦$5", @"$\alpha¦$ $5")]
    public void KeepAwayFromWhatWouldBreakTheFormula(string before, string after) =>
        AssertInserts(before, "alpha", after);

    [Theory]
    [InlineData("a «b» c", "root", @"a $\sqrt{b}¦$ c")]
    [InlineData("a «b »c", "fraction", @"a $\frac{b}{¦}$ c")]
    [InlineData("a «H2O» c", "formula", @"a $\ce{H2O}¦$ c")]
    [InlineData("$a «b» c$", "fraction", @"$a \frac{b}{¦} c$")]
    [InlineData("a «$b$» c", "fraction", @"a $\frac{b}{¦}$ c")]
    [InlineData("$«x»$", "power", "$x^{¦}$")]
    [InlineData("$«x»$", "alpha", @"$\alpha¦$")]
    public void PutTheSelectionInTheFirstBlank(string before, string name, string after) =>
        AssertInserts(before, name, after);

    [Theory]
    [InlineData("«a $b$ c» d", @"a $b$ c$\sqrt{¦}$ d")]
    [InlineData("«a\nb» d", "a\nb$\\sqrt{¦}$ d")]
    [InlineData("«a $b» c$", @"a $b\sqrt{¦} c$")]
    public void GoAfterASelectionNoFormulaCanTake(string before, string after) =>
        AssertInserts(before, "root", after);

    [Theory]
    [InlineData("$x¦$", "power", "$x^{¦}$")]
    [InlineData("$x + ¦$", "power", "$x + ¦^{}$")]
    [InlineData(@"$\frac{¦}{2}$", "index", @"$\frac{¦_{}}{2}$")]
    [InlineData(@"$\ce{SO4¦}$", "charge", @"$\ce{SO4^{¦}}$")]
    [InlineData(@"$\ce{CO2 + C¦}$", "equilibrium", @"$\ce{CO2 + C <=> ¦}$")]
    [InlineData(@"$\ce{CO2 + ¦}$", "charge", @"$\ce{CO2 + ¦^{}}$")]
    public void GoOnFromWhatIsWrittenBefore(string before, string name, string after) =>
        AssertInserts(before, name, after);

    [Theory]
    [InlineData(@"$x = ¦$", "formula", @"$x = \ce{¦}$")]
    [InlineData(@"$\ce{A} + ¦$", "formula", @"$\ce{A} + \ce{¦}$")]
    [InlineData(@"$\ce{A ->[¦] B}$", "alpha", @"$\ce{A ->[\alpha¦] B}$")]
    public void MarkChemistryOnce(string before, string name, string after) => AssertInserts(before, name, after);

    [Theory]
    [InlineData("a\n¦\nb", "a\n$$\\begin{pmatrix} ¦ \\\\  \\end{pmatrix}$$\nb")]
    [InlineData("a ¦", @"a $\begin{pmatrix} ¦ \\  \end{pmatrix}$")]
    public void GiveRowsALineOfTheirOwnWhereThereIsOne(string before, string after) =>
        AssertInserts(before, "column", after);

    [Theory]
    [InlineData(@"a $\frac{1¦}{}$ b", @"a $\frac{1}{¦}$ b")]
    [InlineData(@"a $\frac{1}{2¦}$ b", @"a $\frac{1}{2}$¦ b")]
    [InlineData(@"$\frac{\sqrt{x¦}}{}$", @"$\frac{\sqrt{x}}{¦}$")]
    [InlineData(@"$\ce{A¦ -> }$", @"$\ce{A -> ¦}$")]
    [InlineData(@"$\ce{OH¦-}$", @"$\ce{OH-}$¦")]
    [InlineData(@"$\ce{Fe¦ + O2}$", @"$\ce{Fe + O2}$¦")]
    [InlineData(@"$$x¦$$", "$$x$$¦")]
    public void StepFromBlankToBlankAndOut(string before, string after) =>
        Assert.Equal(Read(after), FormulaWriting.ToNextBlank(Read(before)));

    [Theory]
    [InlineData("a ¦ b")]
    [InlineData("$x$¦")]
    [InlineData("¦$x$")]
    [InlineData("$x = ¦")]
    public void LeaveTheTabKeyAloneElsewhere(string text) =>
        Assert.Null(FormulaWriting.ToNextBlank(Read(text)));

    [Theory]
    [InlineData(@"$\alpha¦$", "x", true)]
    [InlineData(@"$\alpha¦$", "2", false)]
    [InlineData(@"$\alpha¦$", "", false)]
    [InlineData(@"$\sqrt{¦}$", "x", false)]
    [InlineData("$h = 1$¦", "2", true)]
    [InlineData("$h = 1$¦", "a", false)]
    [InlineData("$h = 1$¦", ".", false)]
    [InlineData("$¦^{2}$", "2", false)]
    [InlineData("$$¦^{2}$$", "2", false)]
    [InlineData("¦", "2", false)]
    public void KeepALetterApartFromTheCommandBeforeIt(string text, string typed, bool needsSpace) =>
        Assert.Equal(needsSpace, FormulaWriting.NeedsSpace(Read(text), typed));

    // What ROADMAP asks of the panel, with nothing typed but numbers and
    // formulas anyone can write.
    [Fact]
    public void WriteAReactionWithoutAnyLatexTyped()
    {
        var at = Insert(Read("¦"), "equilibrium");
        at = FormulaWriting.ToNextBlank(Type(at, "CO2 + C"))!.Value;
        at = FormulaWriting.ToNextBlank(Type(at, "2CO"))!.Value;

        Assert.Equal(Read(@"$\ce{CO2 + C <=> 2CO}$¦"), at);
    }

    // Wherever the cursor is and whatever is selected, nothing is lost but
    // what a symbol without blanks takes the place of.
    [Fact]
    public void KeepEveryWordAroundIt()
    {
        const string text = "a $x$ **b** $$y$$ `$c`\n\n$$\nz\n$$\n- $5 \\$ $\\ce{H2 -> }$ $";
        foreach (var symbol in new[] { Named("fraction"), Named("charge"), Named("matrix") })
            for (var start = 0; start <= text.Length; start++)
                for (var end = start; end <= text.Length; end++)
                {
                    var made = FormulaWriting.Insert(new(text, start, end), symbol);

                    Assert.InRange(made.Start, 0, made.Text.Length);
                    Assert.Equal(made.Start, made.End);
                    var rest = new Queue<char>(text);
                    foreach (var sign in made.Text)
                        if (rest.Count > 0 && rest.Peek() == sign)
                            rest.Dequeue();
                    Assert.Empty(rest);
                }
    }

    [Theory]
    [InlineData("With ¦", "With $V¦$")]
    [InlineData("With¦ it", "With $V$¦ it")]
    [InlineData("¦it", "$V$ ¦it")]
    [InlineData("$x$¦", "$x$ $V$¦")]
    [InlineData("¦$x$", "$V$ ¦$x$")]
    [InlineData("a «b» c", "a b $V$¦ c")]
    [InlineData("$E = ¦$", "$E = v¦$")]
    [InlineData("$$E = ¦ f$$", "$$E = v¦ f$$")]
    [InlineData("$¦$", "$v¦$")]
    public void WriteAConstantWholeOrOnlyItsValueInAFormula(string before, string after)
    {
        var gas = ConstantShould.Named("Gas constant");
        foreach (var isRounded in new[] { true, false })
        {
            var expected = after
                .Replace("V¦$", "V$¦").Replace("V", isRounded ? gas.Rounded : gas.Full)
                .Replace("v", isRounded ? gas.RoundedValue : gas.FullValue);

            Assert.Equal(Read(expected), FormulaWriting.Insert(Read(before), gas, isRounded));
        }
    }

    private static Symbol Named(string name) =>
        SymbolGroup.All.SelectMany(group => group.Symbols).Single(symbol => symbol.Name == name);

    private static SelectedText Insert(SelectedText from, string name) => FormulaWriting.Insert(from, Named(name));

    private static SelectedText Type(SelectedText at, string typed) =>
        new(at.Text.Insert(at.Start, typed), at.Start + typed.Length, at.Start + typed.Length);

    private static void AssertInserts(string before, string name, string after) =>
        Assert.Equal(Read(after), Insert(Read(before), name));

    private static SelectedText Read(string marked)
    {
        var cursor = marked.IndexOf('¦');
        if (cursor >= 0)
            return new(marked.Remove(cursor, 1), cursor, cursor);

        var start = marked.IndexOf('«');
        return start < 0
            ? new(marked, 0, 0)
            : new(marked.Replace("«", "").Replace("»", ""), start, marked.IndexOf('»') - 1);
    }
}
