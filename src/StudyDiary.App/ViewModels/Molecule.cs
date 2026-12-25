// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A molecule as it is drawn: atoms at places on a page, and the bonds between
/// them. A bond is about 1 long, and y grows downwards, as on a screen.
/// </summary>
public sealed record Molecule(ImmutableArray<MoleculeAtom> Atoms, ImmutableArray<MoleculeBond> Bonds)
{
    public static readonly Molecule Empty = new([], []);

    public bool IsEmpty => Atoms.IsEmpty;

    public IEnumerable<MoleculeBond> BondsOf(int atom) =>
        Bonds.Where(bond => bond.From == atom || bond.To == atom);

    /// <summary>The atom at a place, or else the bond there, or neither.</summary>
    /// <param name="atomReach">How far from an atom still counts.</param>
    /// <param name="bondReach">How far from a bond does.</param>
    public (int? Atom, int? Bond) NearestTo(double x, double y, double atomReach, double bondReach)
    {
        var atom = Enumerable.Range(0, Atoms.Length).Select(i => (Number: i, Distance: Atoms[i].DistanceTo(x, y)))
            .Where(near => near.Distance <= atomReach).OrderBy(near => near.Distance).Select(near => (int?)near.Number).FirstOrDefault();
        if (atom is not null)
            return (atom, null);

        return (null, Enumerable.Range(0, Bonds.Length).Select(i => (Number: i, Distance: DistanceToBond(Bonds[i])))
            .Where(near => near.Distance <= bondReach).OrderBy(near => near.Distance).Select(near => (int?)near.Number).FirstOrDefault());

        double DistanceToBond(MoleculeBond bond)
        {
            var (a, b) = (Atoms[bond.From], Atoms[bond.To]);
            var square = (b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y);
            // How far along the bond the nearest point of it is.
            var along = square == 0 ? 0 : Math.Clamp(((x - a.X) * (b.X - a.X) + (y - a.Y) * (b.Y - a.Y)) / square, 0, 1);
            return Math.Sqrt(Math.Pow(a.X + along * (b.X - a.X) - x, 2) + Math.Pow(a.Y + along * (b.Y - a.Y) - y, 2));
        }
    }

    /// <summary>
    /// The atom or bond beside another on the page, for the arrow keys: the
    /// nearest one that lies more that way than to the side. Neither when there
    /// is none, and the first atom from nowhere.
    /// </summary>
    /// <param name="right">1 to the right, -1 to the left, 0 straight up or down.</param>
    /// <param name="down">1 down and -1 up.</param>
    public (int? Atom, int? Bond) Beside(int? atom, int? bond, int right, int down)
    {
        if (atom is null && bond is null)
            return (IsEmpty ? null : 0, null);

        var (x, y) = atom is { } from ? (Atoms[from].X, Atoms[from].Y) : MiddleOf(Bonds[bond!.Value]);
        return Enumerable.Range(0, Atoms.Length).Select(i => (Atom: (int?)i, Bond: (int?)null, At: (Atoms[i].X, Atoms[i].Y)))
            .Concat(Enumerable.Range(0, Bonds.Length).Select(i => (Atom: (int?)null, Bond: (int?)i, At: MiddleOf(Bonds[i]))))
            .Select(other => (other.Atom, other.Bond,
                Ahead: (other.At.X - x) * right + (other.At.Y - y) * down,
                Aside: Math.Abs((other.At.X - x) * down) + Math.Abs((other.At.Y - y) * right)))
            .Where(other => other.Ahead > 0.01 && other.Aside <= other.Ahead * 1.01)
            .OrderBy(other => other.Ahead + other.Aside)
            .Select(other => (other.Atom, other.Bond))
            .FirstOrDefault();

        (double X, double Y) MiddleOf(MoleculeBond of) =>
            ((Atoms[of.From].X + Atoms[of.To].X) / 2, (Atoms[of.From].Y + Atoms[of.To].Y) / 2);
    }

    public IEnumerable<int> NeighboursOf(int atom) => BondsOf(atom).Select(bond => bond.OtherThan(atom));
}

/// <param name="Hydrogens">How many it has that are not atoms of their own in the drawing.</param>
/// <param name="Mass">Which isotope it is, or 0 for the usual mix.</param>
/// <param name="Unpaired">How many of its electrons have no partner.</param>
public readonly record struct MoleculeAtom(
    string Element, double X, double Y, int Hydrogens = 0, int Charge = 0, int Mass = 0, int Unpaired = 0)
{
    public double DistanceTo(double x, double y) => Math.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y));
}

/// <param name="From">Which atom, by its number. A wedge is thin at this end.</param>
/// <param name="Order">1, 2 or 3.</param>
public readonly record struct MoleculeBond(int From, int To, int Order = 1, BondSide Side = BondSide.Flat)
{
    public int OtherThan(int atom) => From == atom ? To : From;
}

/// <summary>Whether a bond lies in the page, or reaches out of it.</summary>
public enum BondSide
{
    Flat,

    /// <summary>Towards the reader: a solid wedge.</summary>
    Front,

    /// <summary>Away from the reader: a dashed one.</summary>
    Back,
}
