// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class GraphFormulaShould
{
    [Theory]
    [InlineData("x", 3, 3)]
    [InlineData("1 + 2*3", 0, 7)]
    [InlineData("(1 + 2)*3", 0, 9)]
    [InlineData("10 - 4 - 3", 0, 3)]
    [InlineData("12/3/2", 0, 2)]
    [InlineData("1/2x", 4, 2)]
    [InlineData("2^3^2", 0, 512)]
    [InlineData("-x^2", 3, -9)]
    [InlineData("(-x)^2", 3, 9)]
    [InlineData("2^-x", 1, 0.5)]
    [InlineData("--x", 2, 2)]
    [InlineData("3*-x", 2, -6)]
    [InlineData("abs(x)", -4, 4)]
    [InlineData("sqrt(x)", 9, 3)]
    [InlineData("ln(e)", 0, 1)]
    [InlineData("log(1000)", 0, 3)]
    [InlineData("sin(pi/2)", 0, 1)]
    [InlineData("arctan(1)", 0, Math.PI / 4)]
    [InlineData("cosh(0) + tanh(0) + sinh(0)", 0, 1)]
    public void KeepTheRulesOfArithmetic(string formula, double x, double value) => Equals(formula, x, value);

    [Theory]
    [InlineData("2x", 3, 6)]
    [InlineData("2x²", 3, 18)]
    [InlineData("x³ − 2·x", 2, 4)]
    [InlineData("2(x+1)", 3, 8)]
    [InlineData("(x+1)(x-1)", 3, 8)]
    [InlineData("x e^x", 1, Math.E)]
    [InlineData("2πx", 1, 2 * Math.PI)]
    [InlineData("√x", 16, 4)]
    [InlineData("√(x+9)", 16, 5)]
    [InlineData("SIN(X)", 0, 0)]
    [InlineData("0,5x", 4, 2)]
    [InlineData(".5x", 4, 2)]
    [InlineData("x**2", 3, 9)]
    [InlineData("[x+1]*2", 3, 8)]
    [InlineData("|x|", -3, 3)]
    [InlineData("3|x|", -3, 9)]
    [InlineData("|x|/x", -3, -1)]
    [InlineData("|x - |x||", -3, 6)]
    [InlineData("|(|x| - 5)|", 3, 2)]
    public void ReadWhatPeopleType(string formula, double x, double value) => Equals(formula, x, value);

    [Theory]
    [InlineData("sin 2x")]
    [InlineData("sin(2x)")]
    [InlineData("sin2x")]
    [InlineData("sin(2x")]
    public void TakeTheSineOfAWholeProduct(string formula) => Equals(formula, 0.4, Math.Sin(0.8));

    [Fact]
    public void TakeTheNextFunctionAsAFactor() => Equals("sin x cos x", 0.4, Math.Sin(0.4) * Math.Cos(0.4));

    [Theory]
    [InlineData("sin²(x)")]
    [InlineData("sin^2(x)")]
    [InlineData("sin^2 x")]
    [InlineData("sin(x)^2")]
    [InlineData("(sin x)²")]
    public void SquareASine(string formula) => Equals(formula, 0.4, Math.Pow(Math.Sin(0.4), 2));

    // As calculators write it. "2e" alone is twice Euler's number.
    [Theory]
    [InlineData("2e3", 2000)]
    [InlineData("2e-3", 0.002)]
    [InlineData("2E+3", 2000)]
    [InlineData("2e", 2 * Math.E)]
    [InlineData("2e^2", 2 * Math.E * Math.E)]
    [InlineData("2e - 3", 2 * Math.E - 3)]
    public void KnowAPowerOfTen(string formula, double value) => Equals(formula, 0, value);

    [Theory]
    [InlineData("", "The formula is not finished.")]
    [InlineData("  ", "The formula is not finished.")]
    [InlineData("x +", "The formula is not finished.")]
    [InlineData("sin", "The formula is not finished.")]
    [InlineData("x*/2", "The formula is not finished.")]
    [InlineData("()", "There is nothing in the brackets.")]
    [InlineData("x)", "There is a bracket too many.")]
    [InlineData("|x", "The second | is missing.")]
    [InlineData("x + a", "“a” has no value here. The graph runs over x.")]
    [InlineData("y", "“y” has no value here. The graph runs over x.")]
    [InlineData("x = 2", "“=” can't be used in a formula.")]
    [InlineData("1.2.3x", "“1.2.3” is not a number.")]
    public void SayWhatIsWrong(string formula, string problem)
    {
        var reading = GraphFormula.Read(formula);

        Assert.Null(reading.Function);
        Assert.Equal(problem, reading.Problem);
    }

    // From a damaged file, which must not stop the app.
    [Fact]
    public void RefuseAFormulaWithoutEnd()
    {
        Assert.NotNull(GraphFormula.Read(new string('(', 100_000)).Problem);
        Assert.NotNull(GraphFormula.Read(new string('(', GraphFormula.LongestText)).Problem);
        Assert.NotNull(GraphFormula.Read(new string('-', GraphFormula.LongestText)).Problem);
    }

    [Theory]
    [InlineData("-10", -10.0)]
    [InlineData("2π", 2 * Math.PI)]
    [InlineData("1/4", 0.25)]
    [InlineData("1e-9", 1e-9)]
    [InlineData("0,5", 0.5)]
    [InlineData("x", null)]
    [InlineData("", null)]
    [InlineData("1/0", null)]
    [InlineData("ten", null)]
    public void ReadANumber(string text, double? number)
    {
        if (number is { } expected)
            Assert.Equal(expected, GraphFormula.ReadNumber(text)!.Value, 1e-12);
        else
            Assert.Null(GraphFormula.ReadNumber(text));
    }

    private static void Equals(string formula, double x, double value)
    {
        var reading = GraphFormula.Read(formula);

        Assert.Null(reading.Problem);
        Assert.Equal(value, reading.Function!(x), 1e-9);
    }
}
