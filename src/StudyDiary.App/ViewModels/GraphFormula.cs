// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Reads a formula as people write one, such as "2x", "sin 2x", "x² - y²" or
/// "e^(-a x)", and makes a function of it. It is small enough to need no
/// library: numbers, letters, the usual signs and <see cref="Functions"/>.
/// </summary>
public static class GraphFormula
{
    // Brackets in brackets are read by methods that call themselves, so a text
    // without end from a damaged file would use up the stack.
    internal const int LongestText = 300;

    private static readonly Dictionary<string, Func<double, double>> Functions = new()
    {
        ["sin"] = Math.Sin, ["cos"] = Math.Cos, ["tan"] = Math.Tan,
        ["asin"] = Math.Asin, ["acos"] = Math.Acos, ["atan"] = Math.Atan,
        ["arcsin"] = Math.Asin, ["arccos"] = Math.Acos, ["arctan"] = Math.Atan,
        ["sinh"] = Math.Sinh, ["cosh"] = Math.Cosh, ["tanh"] = Math.Tanh,
        ["exp"] = Math.Exp, ["ln"] = Math.Log, ["log"] = Math.Log10,
        ["sqrt"] = Math.Sqrt, ["abs"] = Math.Abs,
    };

    // The longest first: "sinh" begins with "sin".
    private static readonly string[] Names = [.. Functions.Keys.Append("pi").OrderByDescending(name => name.Length)];

    /// <summary>The formula as a function of x, or why it is none.</summary>
    public static GraphFormulaReading Read(string text) => Read(text, GraphVariables.X);

    /// <param name="over">What the function is of.</param>
    /// <param name="values">What the other letters stand for. One that is not in it is 1.</param>
    public static GraphFormulaReading Read(string text, GraphVariables over, IReadOnlyDictionary<char, double>? values = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(over);

        if (text.Length > LongestText)
            return new(null, "This formula is too long.");

        ImmutableArray<char>? letters = null;
        try
        {
            var signs = Signs(text, over);
            letters = [.. signs.Where(sign => sign.IsLetter).Select(sign => sign.Text[0]).Distinct().Order()];
            return new(new Parser(signs, over, values).Whole(), null) { Letters = letters };
        }
        // Thrown only here below, and never seen outside.
        catch (NotAFormulaException e)
        {
            return new(null, e.Message) { Letters = letters };
        }
    }

    /// <summary>A number, which may be written as "2π" or "1/3", or null.</summary>
    public static double? ReadNumber(string text) =>
        Read(text, GraphVariables.None) is { OfTwo: { } function, Letters: [] }
            && function(0, 0) is var number && double.IsFinite(number) ? number : null;

    private sealed class NotAFormulaException(string message) : Exception(message);

    /// <summary>A number, a name or a sign of its own.</summary>
    /// <param name="IsLetter">Whether it is a name that stands for a number the user chooses.</param>
    private readonly record struct Sign(string Text, double? Number = null, bool IsLetter = false)
    {
        public bool IsName => Number is null && char.IsLetter(Text[0]);
    }

    private static List<Sign> Signs(string typed, GraphVariables over)
    {
        // Other ways to type the same.
        var text = typed.ToLowerInvariant()
            .Replace("²", "^2").Replace("³", "^3").Replace("**", "^").Replace('−', '-').Replace('–', '-')
            .Replace('·', '*').Replace('×', '*').Replace('÷', '/').Replace("√", "sqrt").Replace("π", "pi")
            .Replace('[', '(').Replace(']', ')').Replace(',', '.');
        if (over == GraphVariables.Angle)
            text = text.Replace("theta", "θ").Replace("phi", "φ");
        var signs = new List<Sign>();

        for (var i = 0; i < text.Length;)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }

            if (char.IsAsciiDigit(text[i]) || text[i] == '.')
            {
                var end = i;
                while (end < text.Length && (char.IsAsciiDigit(text[end]) || text[end] == '.'))
                    end++;
                // "2e-3" is a small number, as calculators write it, and not 2e - 3.
                var power = end + 1 < text.Length && text[end] == 'e' && text[end + 1] is '+' or '-' ? end + 2 : end + 1;
                if (end < text.Length && text[end] == 'e' && power < text.Length && char.IsAsciiDigit(text[power]))
                {
                    end = power;
                    while (end < text.Length && char.IsAsciiDigit(text[end]))
                        end++;
                }

                var digits = text[i..end];
                if (!double.TryParse(digits, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var number))
                    throw new NotAFormulaException($"“{digits}” is not a number.");
                signs.Add(new(digits, number));
                i = end;
            }
            else if (text[i] is '+' or '-' or '*' or '/' or '^' or '(' or ')' or '|')
            {
                signs.Add(new(text[i].ToString()));
                i++;
            }
            else if (NameAt(text, i) is { } known)
            {
                signs.Add(new(known));
                i += known.Length;
            }
            else if (char.IsLetter(text[i]))
            {
                var end = i + 1;
                while (end < text.Length && char.IsLetter(text[end]) && NameAt(text, end) is null)
                    end++;
                signs.AddRange(Letters(text[i..end], over));
                i = end;
            }
            else
            {
                throw new NotAFormulaException($"“{text[i]}” can't be used in a formula.");
            }
        }

        return signs;
    }

    private static string? NameAt(string text, int at) =>
        Names.FirstOrDefault(name => string.CompareOrdinal(text, at, name, 0, name.Length) == 0);

    // Letters with nothing between them, such as "ax" or "xy".
    private static IEnumerable<Sign> Letters(string together, GraphVariables over)
    {
        // A misspelt name would come out as a product, with a slider for each letter.
        if (together.Where(IsFree).Take(2).ToArray() is [var first, var second])
            throw new NotAFormulaException($"“{together}” is not known. Two letters times each other are written {first}·{second}.");
        if (together.FirstOrDefault(letter => letter is 'x' or 'y' && over.IndexOf(letter) < 0) is var astray and not '\0')
            throw new NotAFormulaException($"“{astray}” has no value here. The graph runs over {over.Name}.");

        return together.Select(letter => new Sign(letter.ToString(), IsLetter: IsFree(letter)));

        bool IsFree(char letter) => letter is not ('e' or 'x' or 'y') && over.IndexOf(letter) < 0;
    }

    // One method for each strength of sign, from the weakest to the strongest.
    // Each gives a function made of the functions of its parts.
    private sealed class Parser(List<Sign> signs, GraphVariables over, IReadOnlyDictionary<char, double>? values)
    {
        private const string Unfinished = "The formula is not finished.";

        private int _at;
        private bool _isInBars;

        public Func<double, double, double> Whole()
        {
            var sum = Sum();
            return _at < signs.Count ? throw new NotAFormulaException("There is a bracket too many.") : sum;
        }

        private bool Is(string sign) => _at < signs.Count && signs[_at].Text == sign;

        private bool Take(string sign)
        {
            if (!Is(sign))
                return false;

            _at++;
            return true;
        }

        private Func<double, double, double> Sum()
        {
            var sum = Product();
            while (true)
            {
                var left = sum;
                if (Take("+"))
                {
                    var right = Product();
                    sum = (x, y) => left(x, y) + right(x, y);
                }
                else if (Take("-"))
                {
                    var right = Product();
                    sum = (x, y) => left(x, y) - right(x, y);
                }
                else
                {
                    return sum;
                }
            }
        }

        private Func<double, double, double> Product()
        {
            var product = Signed();
            while (true)
            {
                var left = product;
                if (Take("*"))
                {
                    var right = Signed();
                    product = (x, y) => left(x, y) * right(x, y);
                }
                else if (Take("/"))
                {
                    var right = Signed();
                    product = (x, y) => left(x, y) / right(x, y);
                }
                // "2x" and "x sin(x)", with no sign between.
                else if (BeginsAFactor())
                {
                    var right = Power();
                    product = (x, y) => left(x, y) * right(x, y);
                }
                else
                {
                    return product;
                }
            }
        }

        private bool BeginsAFactor() =>
            _at < signs.Count && (signs[_at].Number is not null || signs[_at].IsName || Is("(") || Is("|") && !_isInBars);

        // Weaker than a power, so that -x² is -(x²).
        private Func<double, double, double> Signed()
        {
            if (Take("-"))
            {
                var of = Signed();
                return (x, y) => -of(x, y);
            }

            return Take("+") ? Signed() : Power();
        }

        // From the right: 2^3^2 is 2^(3^2).
        private Func<double, double, double> Power()
        {
            var number = Factor();
            if (!Take("^"))
                return number;

            var power = Signed();
            return (x, y) => Math.Pow(number(x, y), power(x, y));
        }

        private Func<double, double, double> Factor()
        {
            if (_at >= signs.Count)
                throw new NotAFormulaException(Unfinished);

            var sign = signs[_at++];
            if (sign.Number is { } number)
                return (_, _) => number;

            switch (sign.Text)
            {
                case "pi":
                    return (_, _) => Math.PI;
                case "e":
                    return (_, _) => Math.E;
                case "(":
                    return InBrackets();
                // Where a number is expected a bar can only be a first one.
                case "|":
                    var wasInBars = _isInBars;
                    _isInBars = true;
                    var inside = Sum();
                    _isInBars = wasInBars;
                    if (!Take("|"))
                        throw new NotAFormulaException("The second | is missing.");
                    return (x, y) => Math.Abs(inside(x, y));
                case ")":
                    throw new NotAFormulaException(
                        _at >= 2 && signs[_at - 2].Text == "(" ? "There is nothing in the brackets." : "There is a bracket too many.");
                default:
                    if (!sign.IsName)
                        throw new NotAFormulaException(Unfinished);
                    return Functions.TryGetValue(sign.Text, out var function) ? Of(function) : Letter(sign.Text[0]);
            }
        }

        private Func<double, double, double> Letter(char letter)
        {
            switch (over.IndexOf(letter))
            {
                case 0:
                    return (x, _) => x;
                case 1:
                    return (_, y) => y;
                default:
                    // Looked up once here, and not again for each point.
                    var value = values?.GetValueOrDefault(letter, 1) ?? 1;
                    return (_, _) => value;
            }
        }

        // The last ones may be missing, as they are while it is typed.
        private Func<double, double, double> InBrackets()
        {
            var wasInBars = _isInBars;
            _isInBars = false;
            var inside = Sum();
            _isInBars = wasInBars;
            if (!Take(")") && _at < signs.Count)
                throw new NotAFormulaException("A bracket is missing.");
            return inside;
        }

        // "sin²(x)" is the square of the sine, and "sin 2x" the sine of 2x.
        private Func<double, double, double> Of(Func<double, double> function)
        {
            var power = Take("^") ? Signed() : null;
            Func<double, double, double> of;
            if (Take("("))
            {
                of = InBrackets();
            }
            else
            {
                of = Signed();
                while (BeginsAFactor() && !Functions.ContainsKey(signs[_at].Text))
                {
                    var (left, right) = (of, Power());
                    of = (x, y) => left(x, y) * right(x, y);
                }
            }

            return power is null ? (x, y) => function(of(x, y)) : (x, y) => Math.Pow(function(of(x, y)), power(x, y));
        }
    }
}

/// <param name="OfTwo">What the formula says of both variables, or null. One that a graph does not have is passed over.</param>
/// <param name="Problem">Why it says nothing, in words for the user, or null.</param>
public sealed record GraphFormulaReading(Func<double, double, double>? OfTwo, string? Problem)
{
    /// <summary>The same for a formula of one variable.</summary>
    public Func<double, double>? Function => OfTwo is { } of ? x => of(x, 0) : null;

    /// <summary>
    /// The letters that stand for a number the user chooses. Null when the
    /// text could not even be taken apart, so that nobody knows.
    /// </summary>
    public ImmutableArray<char>? Letters { get; init; }
}
