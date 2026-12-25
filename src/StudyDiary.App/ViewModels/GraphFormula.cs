// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Reads a formula of x as people write one, such as "2x", "sin 2x", "x²" or
/// "e^(-x/2)", and makes a function of it. It is small enough to need no
/// library: numbers, the usual signs and <see cref="Functions"/>.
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

    // The longest first: "sinh" begins with "sin", and "exp" with "e".
    private static readonly string[] Names =
        [.. Functions.Keys.Concat(["pi", "e", "x"]).OrderByDescending(name => name.Length)];

    /// <summary>The formula as a function, or why it is none.</summary>
    public static GraphFormulaReading Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length > LongestText)
            return new(null, "This formula is too long.");

        try
        {
            var parser = new Parser(Signs(text));
            var function = parser.Whole();
            return new(function, null) { HasX = parser.HasX };
        }
        // Thrown only here below, and never seen outside.
        catch (NotAFormulaException e)
        {
            return new(null, e.Message);
        }
    }

    /// <summary>A number, which may be written as "2π" or "1/3", or null.</summary>
    public static double? ReadNumber(string text) =>
        Read(text) is { Function: { } function, HasX: false } && function(0) is var number && double.IsFinite(number) ? number : null;

    private sealed class NotAFormulaException(string message) : Exception(message);

    /// <summary>A number, a name or a sign of its own.</summary>
    private readonly record struct Sign(string Text, double? Number = null)
    {
        public bool IsName => Number is null && char.IsAsciiLetter(Text[0]);
    }

    private static List<Sign> Signs(string typed)
    {
        // Other ways to type the same.
        var text = typed.ToLowerInvariant()
            .Replace("²", "^2").Replace("³", "^3").Replace("**", "^").Replace('−', '-').Replace('–', '-')
            .Replace('·', '*').Replace('×', '*').Replace('÷', '/').Replace("√", "sqrt").Replace("π", "pi")
            .Replace('[', '(').Replace(']', ')').Replace(',', '.');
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
            else if (Names.FirstOrDefault(name => string.CompareOrdinal(text, i, name, 0, name.Length) == 0) is { } known)
            {
                signs.Add(new(known));
                i += known.Length;
            }
            else
            {
                throw new NotAFormulaException(char.IsLetter(text[i])
                    ? $"“{text[i]}” has no value here. The graph runs over x."
                    : $"“{text[i]}” can't be used in a formula.");
            }
        }

        return signs;
    }

    // One method for each strength of sign, from the weakest to the strongest.
    // Each gives a function made of the functions of its parts.
    private sealed class Parser(List<Sign> signs)
    {
        private const string Unfinished = "The formula is not finished.";

        private int _at;
        private bool _isInBars;

        public bool HasX { get; private set; }

        public Func<double, double> Whole()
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

        private Func<double, double> Sum()
        {
            var sum = Product();
            while (true)
            {
                var left = sum;
                if (Take("+"))
                {
                    var right = Product();
                    sum = x => left(x) + right(x);
                }
                else if (Take("-"))
                {
                    var right = Product();
                    sum = x => left(x) - right(x);
                }
                else
                {
                    return sum;
                }
            }
        }

        private Func<double, double> Product()
        {
            var product = Signed();
            while (true)
            {
                var left = product;
                if (Take("*"))
                {
                    var right = Signed();
                    product = x => left(x) * right(x);
                }
                else if (Take("/"))
                {
                    var right = Signed();
                    product = x => left(x) / right(x);
                }
                // "2x" and "x sin(x)", with no sign between.
                else if (BeginsAFactor())
                {
                    var right = Power();
                    product = x => left(x) * right(x);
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
        private Func<double, double> Signed()
        {
            if (Take("-"))
            {
                var of = Signed();
                return x => -of(x);
            }

            return Take("+") ? Signed() : Power();
        }

        // From the right: 2^3^2 is 2^(3^2).
        private Func<double, double> Power()
        {
            var number = Factor();
            if (!Take("^"))
                return number;

            var power = Signed();
            return x => Math.Pow(number(x), power(x));
        }

        private Func<double, double> Factor()
        {
            if (_at >= signs.Count)
                throw new NotAFormulaException(Unfinished);

            var sign = signs[_at++];
            if (sign.Number is { } number)
                return _ => number;

            switch (sign.Text)
            {
                case "x":
                    HasX = true;
                    return x => x;
                case "pi":
                    return _ => Math.PI;
                case "e":
                    return _ => Math.E;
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
                    return x => Math.Abs(inside(x));
                case ")":
                    throw new NotAFormulaException(
                        _at >= 2 && signs[_at - 2].Text == "(" ? "There is nothing in the brackets." : "There is a bracket too many.");
                default:
                    return sign.IsName ? Of(Functions[sign.Text]) : throw new NotAFormulaException(Unfinished);
            }
        }

        // The last ones may be missing, as they are while it is typed.
        private Func<double, double> InBrackets()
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
        private Func<double, double> Of(Func<double, double> function)
        {
            var power = Take("^") ? Signed() : null;
            Func<double, double> of;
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
                    of = x => left(x) * right(x);
                }
            }

            return power is null ? x => function(of(x)) : x => Math.Pow(function(of(x)), power(x));
        }
    }
}

/// <param name="Function">What the formula says, or null.</param>
/// <param name="Problem">Why it says nothing, in words for the user, or null.</param>
public sealed record GraphFormulaReading(Func<double, double>? Function, string? Problem)
{
    /// <summary>False for a formula that is the same everywhere.</summary>
    public bool HasX { get; init; }
}
