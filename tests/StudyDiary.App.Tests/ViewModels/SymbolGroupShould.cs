// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SymbolGroupShould
{
    public static TheoryData<string> EverySymbol =>
        [.. SymbolGroup.All.SelectMany(group => group.Symbols).Select(symbol => symbol.Name)];

    private static Symbol Find(string name) =>
        SymbolGroup.All.SelectMany(group => group.Symbols).Single(symbol => symbol.Name == name);

    [Theory]
    [MemberData(nameof(EverySymbol))]
    public void HoldOnlyWhatCanBeDrawn(string name)
    {
        var reading = FormulaReader.Read(Find(name).Drawn, isOnItsOwn: false);

        Assert.Null(reading.Problem);
        Assert.NotEmpty(reading.Layout!.Items);
    }

    // The preview must not call a formula wrong before its blanks are filled.
    [Theory]
    [MemberData(nameof(EverySymbol))]
    public void HoldOnlyWhatIsRightWithEmptyBlanks(string name)
    {
        var made = FormulaWriting.Insert(new("", 0, 0), Find(name)).Text;

        Assert.Null(FormulaReader.Read(made.Trim('$'), isOnItsOwn: false).Problem);
    }

    // Word by word, as someone using the Tab key fills them.
    [Theory]
    [MemberData(nameof(EverySymbol))]
    public void HoldOnlyWhatTheTabKeyCanFill(string name)
    {
        var symbol = Find(name);
        var blanks = symbol.Latex.Count(sign => sign == Symbol.Blank);
        var at = FormulaWriting.Insert(new("", 0, 0), symbol);

        for (var blank = 0; blank < blanks; blank++)
        {
            at = new(at.Text.Insert(at.Start, "7"), at.Start + 1, at.Start + 1);
            at = FormulaWriting.ToNextBlank(at)!.Value;
        }

        if (blanks == 0)
            at = FormulaWriting.ToNextBlank(at)!.Value;

        var filled = symbol.Latex.Replace(Symbol.Blank, '7');
        Assert.Equal(symbol.IsChemistry ? $@"\ce{{{filled}}}" : filled, at.Text.Trim('$'));
        Assert.Equal(at.Text.Length, at.Start);
        Assert.Null(FormulaReader.Read(at.Text.Trim('$'), isOnItsOwn: false).Problem);
    }

    [Fact]
    public void GiveEachSymbolANameOfItsOwn()
    {
        var names = SymbolGroup.All.SelectMany(group => group.Symbols).Select(symbol => symbol.Name).ToList();

        Assert.Equal(names.Distinct(StringComparer.OrdinalIgnoreCase), names);
    }
}
