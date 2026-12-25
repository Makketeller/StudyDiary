// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>Which atoms a molecule has, and how many of each: C7H8 for toluene.</summary>
public static class MoleculeFormula
{
    /// <summary>
    /// Carbon first and hydrogen second. Without carbon it is as in H2SO4 and
    /// NH3: hydrogen first and oxygen last, but after nitrogen and its like.
    /// </summary>
    public static string Of(Molecule molecule)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        return string.Concat(CountsOf(molecule).Select(count => count.Value == 1 ? count.Key : $"{count.Key}{count.Value}"))
            + ChargeOf(molecule, "", "+", "−");
    }

    /// <summary>The same with its numbers low and its charge high, to look at.</summary>
    public static string ToShow(Molecule molecule)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        return string.Concat(CountsOf(molecule).Select(count => count.Value == 1 ? count.Key : count.Key + InDigits(count.Value, "₀₁₂₃₄₅₆₇₈₉")))
            + ChargeOf(molecule, "⁰¹²³⁴⁵⁶⁷⁸⁹", "⁺", "⁻");
    }

    private static IEnumerable<KeyValuePair<string, int>> CountsOf(Molecule molecule)
    {
        var counts = molecule.Atoms.CountBy(atom => atom.Element).ToDictionary();
        var hydrogens = molecule.Atoms.Sum(atom => atom.Hydrogens);
        if (hydrogens > 0)
            counts["H"] = counts.GetValueOrDefault("H") + hydrogens;

        string[] first = counts.ContainsKey("C") ? ["C", "H"]
            : counts.Keys.Any(element => element is "O" or "S" or "Se" or "F" or "Cl" or "Br" or "I") ? ["H"]
            : [];
        string[] last = first is ["C", ..] ? [] : ["O", "H"];
        return counts
            .OrderBy(count => Array.IndexOf(first, count.Key) is >= 0 and var place ? place - first.Length
                : Array.IndexOf(last, count.Key) + 1)
            .ThenBy(count => count.Key, StringComparer.Ordinal);
    }

    private static string ChargeOf(Molecule molecule, string digits, string plus, string minus) =>
        molecule.Atoms.Sum(atom => atom.Charge) switch
        {
            0 => "",
            1 => plus,
            -1 => minus,
            var charge => InDigits(Math.Abs(charge), digits) + (charge > 0 ? plus : minus),
        };

    private static string InDigits(int number, string digits) =>
        digits == "" ? $"{number}" : string.Concat($"{number}".Select(digit => digits[digit - '0']));
}
