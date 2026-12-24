// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Reads a molecule's SMILES code, the line of text that says which atoms it
/// has and how they hold together, and places the atoms on a page. The engine
/// is Indigo, a library outside .NET, so whatever goes wrong with it is caught
/// here, as in <see cref="FormulaReader"/>.
/// </summary>
public static unsafe partial class MoleculeReader
{
    [GeneratedRegex(@"bad valence on (?<element>\w+) having (?<count>\d+)")]
    private static partial Regex TooManyBonds();

    // Larger than anyone draws, and small enough that nobody waits.
    private const int LongestCode = 2000;
    private const int MostAtoms = 200;

    private const string TooLarge = "This molecule is too large to draw.";

    private static readonly Lock OneAtATime = new();
    private static ulong? _session;

    public static MoleculeReading Read(string smiles)
    {
        ArgumentNullException.ThrowIfNull(smiles);

        smiles = smiles.Trim();
        if (smiles.Length == 0)
            return new(null, "There is no code here.");
        if (smiles.Length > LongestCode)
            return new(null, TooLarge);
        if (smiles.StartsWith("InChI", StringComparison.OrdinalIgnoreCase))
            return new(null, "This is an InChI code. The SMILES code is what can be drawn, and it is often given beside it.");
        // Indigo reads other formats too, which all have one of these.
        if (smiles.Any(c => char.IsWhiteSpace(c) || c is '{' or '<'))
            return new(null, "A SMILES code has no spaces in it.");
        // Indigo forgives this one, but an entry would end the code in the wrong place.
        if (smiles.Count(c => c == '(') != smiles.Count(c => c == ')'))
            return new(null, "A bracket in it is not closed.");

        return Ask(() => Drawn(Loaded(smiles)));
    }

    /// <summary>The same molecule with its atoms placed anew, as far apart as they should be.</summary>
    public static MoleculeReading Arrange(Molecule molecule)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        return molecule.IsEmpty ? new(molecule, null) : Ask(() => Drawn(Loaded(MolfileOf(molecule))));
    }

    /// <summary>
    /// The code for a molecule. The same molecule always has the same one,
    /// however it was drawn. Null when Indigo cannot make sense of it.
    /// </summary>
    public static string? CodeFor(Molecule molecule)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        return molecule.IsEmpty ? null : AskForCode(MolfileOf(molecule));
    }

    /// <summary>The one code for a molecule that others may write in other ways.</summary>
    public static string? CodeFor(string smiles) => Read(smiles).Molecule is null ? null : AskForCode(smiles.Trim());

    private static string? AskForCode(string text)
    {
        string? code = null;
        Ask(() =>
        {
            var molecule = Loaded(text);
            Check(Indigo.indigoAromatize(molecule));
            code = Text(Indigo.indigoCanonicalSmiles(molecule));
            return new(null, null);
        });
        // After a space come notes that only some programs read.
        return code?.Split(' ')[0];
    }

    // One at a time, on whichever thread asks, and nothing is left loaded.
    private static MoleculeReading Ask(Func<MoleculeReading> question)
    {
        lock (OneAtATime)
        {
            try
            {
                if (_session is null)
                {
                    Indigo.indigoSetSessionId((_session = Indigo.indigoAllocSessionId()).Value);
                    // The usual way to read rings cannot place the double bonds
                    // in caffeine and other molecules with nitrogen in them.
                    Check(Indigo.indigoSetOption("aromaticity-model", "generic"));
                    // A wedge that says nothing, such as one at a CH3, is no
                    // reason to draw nothing.
                    Check(Indigo.indigoSetOption("ignore-stereochemistry-errors", "true"));
                }

                Indigo.indigoSetSessionId(_session.Value);

                try
                {
                    return question();
                }
                finally
                {
                    _ = Indigo.indigoFreeAllObjects();
                }
            }
            catch (MoleculeException e)
            {
                return new(null, e.Message);
            }
            catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
            {
                return new(null, "The part of Fledge that draws molecules did not start on this computer.");
            }
        }
    }

    private static int Loaded(string text)
    {
        var molecule = Check(Indigo.indigoLoadMoleculeFromString(text));
        var count = Check(Indigo.indigoCountAtoms(molecule));
        return count > MostAtoms ? throw new MoleculeException(TooLarge)
            : count == 0 ? throw new MoleculeException("There are no atoms in this code.")
            : molecule;
    }

    private static MoleculeReading Drawn(int molecule)
    {
        // A carbon with five bonds loads, and is only found by asking.
        if (Text(Indigo.indigoCheckBadValence(molecule)) is { Length: > 0 } wrong)
            throw new MoleculeException(Reason(wrong));

        Check(Indigo.indigoDearomatize(molecule));
        Check(Indigo.indigoLayout(molecule));

        var atoms = ImmutableArray.CreateBuilder<MoleculeAtom>();
        var numbers = new Dictionary<int, int>();
        foreach (var atom in Each(Indigo.indigoIterateAtoms(molecule)))
        {
            int charge, unpaired;
            Check(Indigo.indigoGetCharge(atom, &charge));
            Check(Indigo.indigoGetRadicalElectrons(atom, &unpaired));
            // Read before anything else is asked, which goes in the same place.
            var place = Indigo.indigoXYZ(atom);
            var (x, y) = (place[0], -place[1]);
            numbers[Indigo.indigoIndex(atom)] = atoms.Count;
            atoms.Add(new(
                Text(Indigo.indigoSymbol(atom)), x, y,
                Check(Indigo.indigoCountImplicitHydrogens(atom)), charge, Check(Indigo.indigoIsotope(atom)), unpaired));
        }

        var bonds = ImmutableArray.CreateBuilder<MoleculeBond>();
        foreach (var bond in Each(Indigo.indigoIterateBonds(molecule)))
        {
            var order = Check(Indigo.indigoBondOrder(bond));
            if (order is not (1 or 2 or 3))
                throw new MoleculeException("There is no way to place the double bonds in its rings.");

            bonds.Add(new(
                numbers[Indigo.indigoIndex(Check(Indigo.indigoSource(bond)))],
                numbers[Indigo.indigoIndex(Check(Indigo.indigoDestination(bond)))],
                order,
                Indigo.indigoBondStereo(bond) switch
                {
                    Indigo.Up => BondSide.Front,
                    Indigo.Down => BondSide.Back,
                    _ => BondSide.Flat,
                }));
        }

        return new(new Molecule(atoms.ToImmutable(), bonds.ToImmutable()), null);
    }

    private static List<int> Each(int iterator)
    {
        Check(iterator);
        var items = new List<int>();
        while (Check(Indigo.indigoNext(iterator)) is not 0 and var item)
            items.Add(item);
        return items;
    }

    private static int Check(int answer) =>
        answer >= 0 ? answer : throw new MoleculeException(Reason(Text(Indigo.indigoGetLastError())));

    private static string Text(byte* text) =>
        text is null ? throw new MoleculeException(Reason(Text(Indigo.indigoGetLastError())))
            : Marshal.PtrToStringUTF8((nint)text) ?? "";

    // Indigo speaks to chemists who program. What anyone may run into is said
    // in plain words, and the rest as it says it, without where in its code.
    private static string Reason(string error) =>
        TooManyBonds().Match(error) is { Success: true } many
            ? $"An atom of {many.Groups["element"].Value} has {many.Groups["count"].Value} bonds here, which is more than it can have."
        : error.Contains("cycle", StringComparison.Ordinal) && error.Contains("not closed", StringComparison.Ordinal)
            ? "A ring in it is not closed."
        : error.Contains("query", StringComparison.Ordinal) ? "This is not a SMILES code."
        : error.Contains("pseudo-atom", StringComparison.Ordinal) || error.Contains("R-site", StringComparison.Ordinal)
            ? "The code leaves open what some of the atoms are."
        : error[(error.LastIndexOf(": ", StringComparison.Ordinal) + 1)..].Trim();

    /// <summary>
    /// The molecule in the format chemistry programs hand drawings over in: a
    /// table of atoms with their places, and one of bonds (a V2000 molfile).
    /// </summary>
    private static string MolfileOf(Molecule molecule)
    {
        var file = new StringBuilder("\n\n\n");
        // The 1 is for a drawing that means its wedges.
        Line($"{molecule.Atoms.Length,3}{molecule.Bonds.Length,3}  0  0  1  0  0  0  0  0999 V2000");

        for (var i = 0; i < molecule.Atoms.Length; i++)
        {
            var atom = molecule.Atoms[i];
            // So that no program has to guess how many hydrogens there are.
            // 15 means none: a 0 would be "not said".
            var valence = molecule.BondsOf(i).Sum(bond => bond.Order) + atom.Hydrogens;
            Line($"{atom.X,10:F4}{-atom.Y,10:F4}{0,10:F4} {atom.Element,-3} 0  0  0  0  0{(valence == 0 ? 15 : valence),3}  0  0  0  0  0  0");
        }

        foreach (var bond in molecule.Bonds)
            Line($"{bond.From + 1,3}{bond.To + 1,3}{bond.Order,3}{(bond.Side switch { BondSide.Front => 1, BondSide.Back => 6, _ => 0 }),3}");

        for (var i = 0; i < molecule.Atoms.Length; i++)
        {
            var atom = molecule.Atoms[i];
            if (atom.Charge != 0)
                Line($"M  CHG  1{i + 1,4}{atom.Charge,4}");
            if (atom.Mass != 0)
                Line($"M  ISO  1{i + 1,4}{atom.Mass,4}");
            // One is a doublet, which is number 2, and two are a triplet.
            if (atom.Unpaired != 0)
                Line($"M  RAD  1{i + 1,4}{atom.Unpaired + 1,4}");
        }

        return file.Append("M  END\n").ToString();

        // Always a full stop in a number, whatever the computer's language.
        void Line(FormattableString line) => file.Append(line.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    // Only within this class: outside it a problem is a sentence, not a fault.
    private sealed class MoleculeException(string message) : Exception(message);
}

/// <summary>One of the two is there: the molecule, or why it cannot be drawn.</summary>
public sealed record MoleculeReading(Molecule? Molecule, string? Problem);
