// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>How the numbers at the edge of a graph are written.</summary>
internal static class GraphNumber
{
    /// <param name="step">How far it is to the next one, which says how many decimals are needed.</param>
    public static string ToShow(double number, double step)
    {
        if (Math.Abs(number) < step / 1000)
            return "0";

        var power = (int)Math.Floor(Math.Log10(Math.Abs(number)) + 1e-9);
        var stepPower = (int)Math.Floor(Math.Log10(step) + 1e-9);
        // Far from 1 a number is written with a power of ten.
        var text = power is >= 5 or < -3
            ? (number / Math.Pow(10, power)).ToString("F" + Decimals(power - stepPower), CultureInfo.InvariantCulture) + "×10" + Raised(power)
            : number.ToString("F" + Decimals(-stepPower), CultureInfo.InvariantCulture);

        // A real minus sign, as wide as a plus.
        return text.Replace('-', '−');
    }

    /// <summary>With three digits that count, for a place somebody points at.</summary>
    public static string ToRead(double number) =>
        number == 0 ? "0" : ToShow(number, Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(number)) + 1e-9) - 2));

    /// <summary>A power of ten, for an axis that goes by them.</summary>
    public static string PowerOfTen(int power) =>
        Math.Abs(power) < 3 ? ToShow(Math.Pow(10, power), Math.Pow(10, power)) : "10" + Raised(power);

    // 15 is all that a double holds.
    private static int Decimals(int wanted) => Math.Clamp(wanted, 0, 15);

    private static string Raised(int power) => string.Concat(power.ToString(CultureInfo.InvariantCulture)
        .Select(sign => sign == '-' ? '⁻' : "⁰¹²³⁴⁵⁶⁷⁸⁹"[sign - '0']));
}
