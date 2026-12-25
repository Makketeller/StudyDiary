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
/// What can be added to an atom. Names say what a button shows, and the
/// chemistry is in <see cref="MoleculeBuilding"/>.
/// </summary>
public enum MoleculePiece
{
    Bond,
    DoubleBond,
    Hydroxyl,
    Oxygen,
    Amine,
    Acid,
    Benzene,
    SixRing,
    FiveRing,
}

/// <summary>
/// Puts molecules together, one piece at a time (DESIGN §9). Each step is a
/// function from a molecule to a molecule or to the reason it cannot be done,
/// and the hydrogens follow by themselves: whatever an atom has room for.
/// </summary>
public static class MoleculeBuilding
{
    // Nearer than this, two places are the same place, and an atom that would
    // come on another joins it.
    private const double SamePlace = 0.15;

    // Nearer than this to an atom it is not bound to, a new one is in the way.
    private const double TooNear = 0.55;

    /// <summary>What one can change an atom to.</summary>
    public static readonly ImmutableArray<string> Elements = ["C", "N", "O", "S", "P", "F", "Cl", "Br", "I"];

    public static string NameOf(string element) => element switch
    {
        "C" => "carbon",
        "N" => "nitrogen",
        "O" => "oxygen",
        "S" => "sulfur",
        "P" => "phosphorus",
        "F" => "fluorine",
        "Cl" => "chlorine",
        "Br" => "bromine",
        "I" => "iodine",
        _ => element,
    };

    /// <summary>A first piece, on an empty page: a ring, or two atoms and their bond.</summary>
    public static Molecule Start(MoleculePiece piece)
    {
        var work = new Work(Molecule.Empty);
        if (SizeOf(piece) is { } size)
            work.Ring([], 0, 0, size, -Math.PI / 2, piece is MoleculePiece.Benzene);
        else
            work.Join(work.Atom("C", 0, 0), work.Atom("C", Math.Cos(Math.PI / 6), -Math.Sin(Math.PI / 6)), 1);
        return work.Done();
    }

    public static BuiltMolecule Add(Molecule molecule, int atom, MoleculePiece piece)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var order = piece is MoleculePiece.DoubleBond or MoleculePiece.Oxygen ? 2 : 1;
        if (!HasRoom(molecule, atom, order))
            return new(null, $"This {NameOf(molecule.Atoms[atom].Element)} has no room for {(order == 2 ? "a double bond" : "another bond")}.");

        var work = new Work(molecule);
        var angle = FreeAngle(molecule, atom);
        switch (piece)
        {
            case MoleculePiece.Bond or MoleculePiece.DoubleBond:
                work.Grow(atom, "C", order, angle);
                break;
            case MoleculePiece.Hydroxyl or MoleculePiece.Oxygen:
                work.Grow(atom, "O", order, angle);
                break;
            case MoleculePiece.Amine:
                work.Grow(atom, "N", 1, angle);
                break;
            case MoleculePiece.Acid:
                var carbon = work.Grow(atom, "C", 1, angle, alwaysNew: true);
                work.Grow(carbon, "O", 2, angle - Math.PI / 3, alwaysNew: true);
                work.Grow(carbon, "O", 1, angle + Math.PI / 3, alwaysNew: true);
                break;
            default:
                var size = SizeOf(piece)!.Value;
                var away = 1 + RadiusOf(size);
                var from = molecule.Atoms[atom];
                var ring = work.Ring(
                    [], from.X + away * Math.Cos(angle), from.Y + away * Math.Sin(angle), size, angle + Math.PI,
                    piece is MoleculePiece.Benzene);
                work.Join(atom, ring[0], 1);
                break;
        }

        return new(work.Done(), null) { IsCrowded = work.IsCrowded };
    }

    /// <summary>A ring that has this bond as one of its sides.</summary>
    public static BuiltMolecule AddRing(Molecule molecule, int bond, MoleculePiece piece)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var side = molecule.Bonds[bond];
        if (!HasRoom(molecule, side.From, 1) || !HasRoom(molecule, side.To, 1))
            return new(null, "There is no room for a ring here.");

        var (a, b) = (molecule.Atoms[side.From], molecule.Atoms[side.To]);
        var size = SizeOf(piece)!.Value;
        var away = 0.5 / Math.Tan(Math.PI / size);
        var (acrossX, acrossY) = (-(b.Y - a.Y), b.X - a.X);
        var (x, y) = new[] { 1, -1 }
            .Select(way => (X: (a.X + b.X) / 2 + acrossX * away * way, Y: (a.Y + b.Y) / 2 + acrossY * away * way))
            .MinBy(middle => Crowd(molecule, middle.X, middle.Y, except: -1));

        // Where the new ring meets others, as in pyrene, they share atoms, if
        // those have room for it.
        var work = new Work(molecule);
        work.Ring([side.From, side.To], x, y, size, Math.Atan2(a.Y - y, a.X - x), piece is MoleculePiece.Benzene, joinsOthers: true);
        if (!work.IsPossible)
        {
            work = new Work(molecule);
            work.Ring([side.From, side.To], x, y, size, Math.Atan2(a.Y - y, a.X - x), piece is MoleculePiece.Benzene);
        }

        return new(work.Done(), null) { IsCrowded = work.IsCrowded };
    }

    /// <summary>Another element in the same place, with as many bonds.</summary>
    public static BuiltMolecule Change(Molecule molecule, int atom, string element)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var old = molecule.Atoms[atom];
        if (Hydrogens(element, 0, 0, UsedBy(molecule, atom)) is not { } hydrogens)
        {
            var name = NameOf(element);
            return new(null, $"{char.ToUpperInvariant(name[0])}{name[1..]} can't have that many bonds.");
        }

        return new(molecule with { Atoms = molecule.Atoms.SetItem(atom, new(element, old.X, old.Y, hydrogens)) }, null);
    }

    public static BuiltMolecule ChangeBond(Molecule molecule, int bond, int order)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var old = molecule.Bonds[bond];
        var more = order - old.Order;
        if (more > 0 && (!HasRoom(molecule, old.From, more) || !HasRoom(molecule, old.To, more)))
            return new(null, "The atoms at its ends have no room for that.");

        var work = new Work(molecule);
        work.Change(bond, old with { Order = order, Side = BondSide.Flat });
        return new(work.Done(), null);
    }

    /// <summary>
    /// A single bond out of the page. Its thin end is at the atom with more
    /// neighbours, where it says something. Asked for again, it turns round.
    /// </summary>
    public static BuiltMolecule Tilt(Molecule molecule, int bond, BondSide side)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var old = molecule.Bonds[bond];
        var turns = old.Side == side
            || (old.Side == BondSide.Flat && molecule.NeighboursOf(old.To).Count() > molecule.NeighboursOf(old.From).Count());
        var work = new Work(molecule);
        work.Change(bond, turns ? new(old.To, old.From, 1, side) : old with { Order = 1, Side = side });
        return new(work.Done(), null);
    }

    public static Molecule Remove(Molecule molecule, int atom)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var work = new Work(molecule);
        work.Remove(bond => bond.From == atom || bond.To == atom);
        var left = work.Done();
        return new(
            left.Atoms.RemoveAt(atom),
            [.. left.Bonds.Select(bond => bond with { From = Moved(bond.From), To = Moved(bond.To) })]);

        int Moved(int other) => other > atom ? other - 1 : other;
    }

    public static Molecule RemoveBond(Molecule molecule, int bond)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        var cut = molecule.Bonds[bond];
        var work = new Work(molecule);
        work.Remove(other => other == cut);
        return work.Done();
    }

    // How many bonds an atom can have

    // The usual number first. Sulfur and phosphorus also take more.
    private static int[]? BondsFor(string element) => element switch
    {
        "C" or "Si" => [4],
        "N" or "B" => [3],
        "O" => [2],
        "S" or "Se" => [2, 4, 6],
        "P" => [3, 5],
        "F" or "Cl" or "Br" or "I" => [1],
        _ => null,
    };

    // A charge gives nitrogen one more bond and oxygen one less. Carbon loses
    // one either way.
    private static int FromCharge(string element, int charge) => element switch
    {
        "C" or "Si" => -Math.Abs(charge),
        "B" => -charge,
        _ => charge,
    };

    // How many hydrogens such an atom has, or null when it cannot have so many
    // bonds.
    private static int? Hydrogens(string element, int charge, int unpaired, int used)
    {
        if (BondsFor(element) is not { } usual)
            return null;

        return usual.Select(count => count + FromCharge(element, charge) - unpaired - used)
            .Cast<int?>().FirstOrDefault(left => left >= 0);
    }

    private static int UsedBy(Molecule molecule, int atom) => molecule.BondsOf(atom).Sum(bond => bond.Order);

    // Instead of its hydrogens, or as the double bonds of a sulfur that has none.
    private static bool HasRoom(Molecule molecule, int number, int order)
    {
        var atom = molecule.Atoms[number];
        return atom.Hydrogens >= order
            || order == 2 && Hydrogens(atom.Element, atom.Charge, atom.Unpaired, UsedBy(molecule, number) + 2) is not null;
    }

    // Where there is room on the page

    private static int? SizeOf(MoleculePiece piece) => piece switch
    {
        MoleculePiece.Benzene or MoleculePiece.SixRing => 6,
        MoleculePiece.FiveRing => 5,
        _ => null,
    };

    private static double RadiusOf(int size) => 0.5 / Math.Sin(Math.PI / size);

    private static double Crowd(Molecule molecule, double x, double y, int except) =>
        molecule.Atoms.Where((_, i) => i != except).Sum(atom => 1 / (0.05 + Math.Pow(atom.DistanceTo(x, y), 2)));

    // The way a new bond goes: where a chain would, and otherwise where the
    // fewest atoms are.
    private static double FreeAngle(Molecule molecule, int number)
    {
        var atom = molecule.Atoms[number];
        var taken = molecule.NeighboursOf(number).Select(other => molecule.Atoms[other])
            .Select(other => Math.Atan2(other.Y - atom.Y, other.X - atom.X)).ToList();
        const double third = 2 * Math.PI / 3;
        // The two bonds of a triple one, or of two double ones, are in line.
        var isStraight = molecule.BondsOf(number).Any(bond => bond.Order == 3);
        var angles = taken.Count switch
        {
            0 => [-Math.PI / 6],
            1 when isStraight => [taken[0] + Math.PI],
            1 => [taken[0] + third, taken[0] - third],
            _ => Enumerable.Range(0, 24).Select(step => taken[0] + step * Math.PI / 12),
        };

        return angles.MinBy(angle =>
            Crowd(molecule, atom.X + Math.Cos(angle), atom.Y + Math.Sin(angle), number)
            - (taken.Count > 1 ? 4 * taken.Min(other => Math.Abs(Math.IEEERemainder(angle - other, 2 * Math.PI))) : 0));
    }

    // One step on its way: atoms and bonds that can be added to. The hydrogens
    // are counted again wherever the bonds have changed.
    private sealed class Work(Molecule before)
    {
        private readonly List<MoleculeAtom> _atoms = [.. before.Atoms];
        private readonly List<MoleculeBond> _bonds = [.. before.Bonds];

        /// <summary>Whether a new atom has come so near an old one that the page must be laid out anew.</summary>
        public bool IsCrowded => _atoms.Skip(before.Atoms.Length)
            .Any(atom => before.Atoms.Any(old => atom.DistanceTo(old.X, old.Y) < TooNear));

        public bool IsPossible => Enumerable.Range(0, _atoms.Count).All(i => !HasChanged(i) || NewHydrogens(i) is not null);

        public Molecule Done() => new(
            [.. _atoms.Select((atom, i) => HasChanged(i) ? atom with { Hydrogens = NewHydrogens(i) ?? 0 } : atom)],
            [.. _bonds]);

        public int Atom(string element, double x, double y)
        {
            _atoms.Add(new(element, x, y));
            return _atoms.Count - 1;
        }

        public void Join(int from, int to, int order) => _bonds.Add(new(from, to, order));

        public void Change(int bond, MoleculeBond to) => _bonds[bond] = to;

        public void Remove(Predicate<MoleculeBond> which) => _bonds.RemoveAll(which);

        // An atom at the end of a new bond. When there is one already, it is
        // joined: so a chain closes to a ring.
        public int Grow(int from, string element, int order, double angle, bool alwaysNew = false)
        {
            var (x, y) = (_atoms[from].X + Math.Cos(angle), _atoms[from].Y + Math.Sin(angle));
            var there = alwaysNew ? -1 : _atoms.FindIndex(atom => atom.DistanceTo(x, y) < SamePlace);
            var canJoin = there >= 0 && _atoms[there].Element == element && !AreJoined(from, there) && HasRoom(before, there, order);
            var to = canJoin ? there : Atom(element, x, y);
            Join(from, to, order);
            return to;
        }

        // The corners in order, those that are given first.
        public List<int> Ring(
            IReadOnlyList<int> given, double x, double y, int size, double angle, bool isBenzene, bool joinsOthers = false)
        {
            // Which way round it goes is decided by the second of them.
            var way = given.Count < 2 ? 1
                : Math.Sign(Math.IEEERemainder(Math.Atan2(_atoms[given[1]].Y - y, _atoms[given[1]].X - x) - angle, 2 * Math.PI));
            var ring = new List<int>(given);
            for (var i = given.Count; i < size; i++)
            {
                var at = angle + way * 2 * Math.PI * i / size;
                var (atX, atY) = (x + RadiusOf(size) * Math.Cos(at), y + RadiusOf(size) * Math.Sin(at));
                var there = joinsOthers ? _atoms.FindIndex(atom => atom.DistanceTo(atX, atY) < SamePlace) : -1;
                ring.Add(there >= 0 ? there : Atom("C", atX, atY));
            }

            for (var i = 0; i < size; i++)
            {
                if (!AreJoined(ring[i], ring[(i + 1) % size]))
                    Join(ring[i], ring[(i + 1) % size], 1);
            }

            if (isBenzene)
                Alternate(ring);
            return ring;
        }

        // Every second bond of the ring becomes double, as far as the atoms it
        // shares with other rings have none yet. Of the two ways to do it, the
        // one with more of them.
        private void Alternate(List<int> ring)
        {
            var best = new[] { 0, 1 }.Select(first =>
            {
                var hasDouble = _bonds.Where(bond => bond.Order > 1).SelectMany(bond => new[] { bond.From, bond.To }).ToHashSet();
                var made = new List<int>();
                for (var i = first; i < first + ring.Count - ring.Count % 2; i++)
                {
                    var (a, b) = (ring[i % ring.Count], ring[(i + 1) % ring.Count]);
                    if (hasDouble.Contains(a) || hasDouble.Contains(b) || !CanTakeOne(a) || !CanTakeOne(b))
                        continue;
                    hasDouble.UnionWith([a, b]);
                    made.Add(_bonds.FindIndex(bond => (bond.From == a && bond.To == b) || (bond.From == b && bond.To == a)));
                }

                return made;
            }).MaxBy(made => made.Count)!;

            foreach (var bond in best)
                _bonds[bond] = _bonds[bond] with { Order = 2 };

            bool CanTakeOne(int atom) => Hydrogens(_atoms[atom].Element, _atoms[atom].Charge, _atoms[atom].Unpaired, Used(atom)) >= 1;
        }

        private bool AreJoined(int a, int b) =>
            _bonds.Any(bond => (bond.From == a && bond.To == b) || (bond.From == b && bond.To == a));

        private int Used(int atom) => _bonds.Where(bond => bond.From == atom || bond.To == atom).Sum(bond => bond.Order);

        private bool HasChanged(int atom) => atom >= before.Atoms.Length || Used(atom) != UsedBy(before, atom);

        // An element without a rule, such as a metal, gives up what it has.
        private int? NewHydrogens(int number)
        {
            var atom = _atoms[number];
            if (BondsFor(atom.Element) is not null)
                return Hydrogens(atom.Element, atom.Charge, atom.Unpaired, Used(number));

            var left = atom.Hydrogens + UsedBy(before, number) - Used(number);
            return left < 0 ? null : Math.Min(left, atom.Hydrogens);
        }
    }
}

/// <summary>One of the two is there: the molecule, or why it cannot be so.</summary>
public sealed record BuiltMolecule(Molecule? Molecule, string? Problem)
{
    /// <summary>Whether its atoms are in each other's way, so that it has to be laid out anew.</summary>
    public bool IsCrowded { get; init; }
}
