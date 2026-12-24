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
/// A physical constant the app knows. The list is a file, with where it is
/// from at its top. In an entry it is an ordinary formula, so any program that
/// draws LaTeX shows it, and a later list changes nothing already written.
/// </summary>
/// <param name="Group">The heading it stands under.</param>
/// <param name="AlsoKnownAs">Other words that find it.</param>
/// <param name="Symbol">In LaTeX, as the unit is.</param>
/// <param name="Digits">
/// In groups of three. A number in brackets is how uncertain the last digits
/// are, and "…" means that an exact value goes on.
/// </param>
/// <param name="Power">The power of ten the digits are times.</param>
public sealed record Constant(
    string Group, string Name, string AlsoKnownAs, string Symbol, string Digits, int Power, string Unit)
{
    private const int DigitsWhenRounded = 4;

    private static readonly Lazy<IReadOnlyList<Constant>> LazyAll = new(() =>
    {
        using var file = typeof(Constant).Assembly.GetManifestResourceStream("constants.txt")!;
        using var reader = new StreamReader(file);

        var constants = new List<Constant>();
        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith('#') && line.Split('\t') is [var group, var name, var also, var symbol, var digits, var power, var unit])
                constants.Add(new(group, name, also, symbol, digits, int.Parse(power, CultureInfo.InvariantCulture), unit));
        }

        return constants;
    });

    private static readonly Lazy<IReadOnlyDictionary<string, Constant>> ByLatex = new(() =>
        All.SelectMany(constant => new[] { (Latex: constant.Rounded, constant), (Latex: constant.Full, constant) })
            .DistinctBy(pair => pair.Latex).ToDictionary(pair => pair.Latex, pair => pair.constant));

    public static IReadOnlyList<Constant> All => LazyAll.Value;

    /// <summary>The one a formula says, exactly as the app writes it, or null.</summary>
    public static Constant? WithLatex(string latex) => ByLatex.Value.GetValueOrDefault(latex);

    /// <summary>The symbol and its value to four digits.</summary>
    public string Rounded => $"{Symbol} = {RoundedValue}";

    /// <summary>The symbol and its value with every digit that is known.</summary>
    public string Full => $"{Symbol} = {FullValue}";

    /// <summary>The value and its unit alone, for within a formula.</summary>
    public string FullValue => WithUnit(Spaced(Digits), Power);

    public string RoundedValue
    {
        get
        {
            // decimal, which counts in tens: a double would not round 6.62607015e-34 as it is written.
            var plain = new string([.. Digits.TakeWhile(sign => sign is not ('(' or '…')).Where(sign => sign != ' ')]);
            var number = decimal.Parse(plain, CultureInfo.InvariantCulture);

            // As one digit before the point, times a power of ten.
            var (size, power) = (Math.Abs(number), Power);
            for (; size >= 10; size /= 10)
                power++;
            for (; size < 1; size *= 10)
                power--;
            size = Math.Round(size, DigitsWhenRounded - 1, MidpointRounding.AwayFromZero);
            if (size >= 10)
                (size, power) = (size / 10, power + 1);

            var sign = number < 0 ? "-" : "";
            // A number people would write out is written out.
            if (power is < -1 or > 4)
                return WithUnit(sign + size.ToString("F3", CultureInfo.InvariantCulture), power);

            // Only a constant with a power of ten of its own differs from its digits here.
            var value = Math.Abs(number);
            for (var i = 0; i < Power; i++)
                value *= 10;
            for (var i = 0; i > Power; i--)
                value /= 10;
            var decimals = Math.Max(0, DigitsWhenRounded - 1 - power);
            value = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
            var text = value.ToString(value >= 10_000 ? "#,0" : "F" + decimals, CultureInfo.InvariantCulture);
            return WithUnit(sign + text.Replace(",", @"\,", StringComparison.Ordinal), 0);
        }
    }

    private static string Spaced(string digits) =>
        digits.Replace(" ", @"\,", StringComparison.Ordinal).Replace("…", @"\ldots", StringComparison.Ordinal);

    private string WithUnit(string digits, int power) =>
        digits + (power == 0 ? "" : $@"\times 10^{{{power.ToString(CultureInfo.InvariantCulture)}}}") + (Unit.Length == 0 ? "" : $@"\,{Unit}");
}
