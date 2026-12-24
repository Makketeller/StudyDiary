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
/// A molecule as lines, wedges and letters, in the way chemists draw them:
/// carbon atoms are only corners, and the rest have their letters, with the
/// hydrogens they hold. All of it is in lengths of a bond, so the view only
/// decides how large that is.
/// </summary>
public sealed class MoleculeDrawing
{
    /// <summary>How large the letters are.</summary>
    public const double LetterSize = 0.42;

    /// <summary>How large those above and below the line are.</summary>
    public const double SmallLetterSize = 0.29;

    // How far apart the lines of a double or triple bond are, and how much
    // shorter one inside a ring is, at each end.
    private const double Apart = 0.16;
    private const double Shorter = 0.13;

    private const double HalfWedge = 0.1;
    private const int Dashes = 6;

    // Between a letter and the lines that go to it.
    private const double Air = 0.08;

    // The height of a capital, as a part of its size.
    private const double Capital = 0.73;

    private readonly Molecule _molecule;
    private readonly List<DrawnLine> _lines = [];
    private readonly List<DrawnWedge> _wedges = [];
    private readonly List<DrawnLetters> _letters = [];
    private readonly ILookup<int, DrawnLetters> _lettersOf;

    public MoleculeDrawing(Molecule molecule)
    {
        ArgumentNullException.ThrowIfNull(molecule);

        _molecule = molecule;
        _lettersOf = Enumerable.Range(0, molecule.Atoms.Length)
            .SelectMany(atom => LettersOf(atom).Select(letters => (atom, letters)))
            .ToLookup(pair => pair.atom, pair => pair.letters);
        _letters.AddRange(_lettersOf.SelectMany(letters => letters));
        foreach (var bond in molecule.Bonds)
            Draw(bond);

        var xs = _lines.SelectMany(line => new[] { line.X1, line.X2 }).Concat(molecule.Atoms.Select(atom => atom.X))
            .Concat(_letters.SelectMany(letters => new[] { letters.X - letters.Width / 2, letters.X + letters.Width / 2 })).ToList();
        var ys = _lines.SelectMany(line => new[] { line.Y1, line.Y2 }).Concat(molecule.Atoms.Select(atom => atom.Y))
            .Concat(_letters.SelectMany(letters => new[] { letters.Y - letters.Size / 2, letters.Y + letters.Size / 2 })).ToList();
        if (xs.Count > 0)
            (Left, Top, Right, Bottom) = (xs.Min() - Air, ys.Min() - Air, xs.Max() + Air, ys.Max() + Air);
    }

    public IReadOnlyList<DrawnLine> Lines => _lines;

    public IReadOnlyList<DrawnWedge> Wedges => _wedges;

    public IReadOnlyList<DrawnLetters> Letters => _letters;

    public double Left { get; }

    public double Top { get; }

    public double Right { get; }

    public double Bottom { get; }

    // Letters

    private bool HasLetters(int atom) =>
        _molecule.Atoms[atom] is { Element: not "C" } or { Charge: not 0 } or { Mass: not 0 } or { Unpaired: not 0 }
        || !_molecule.BondsOf(atom).Any();

    // The atom's own letters stand on its place. Its hydrogens go to the side
    // that has no bonds.
    private IEnumerable<DrawnLetters> LettersOf(int number)
    {
        if (!HasLetters(number))
            yield break;

        var atom = _molecule.Atoms[number];
        var name = new DrawnLetters(atom.Element, atom.X, atom.Y, LetterSize);
        yield return name;

        var (left, right) = (atom.X - name.Width / 2, atom.X + name.Width / 2);
        var side = atom.Hydrogens == 0 ? Side.Right : FreeSide(number);
        var count = atom.Hydrogens > 1 ? $"{atom.Hydrogens}" : "";

        if (atom.Hydrogens > 0 && side is Side.Left)
        {
            if (count != "")
                yield return Before(ref left, count, SmallLetterSize, Low);
            yield return Before(ref left, "H", LetterSize, 0);
        }
        else if (atom.Hydrogens > 0)
        {
            // Over or under the atom, they begin where it does.
            var (at, down) = side switch
            {
                Side.Above => (atom.X - DrawnLetters.WidthOf("H", LetterSize) / 2, -LetterSize),
                Side.Below => (atom.X - DrawnLetters.WidthOf("H", LetterSize) / 2, LetterSize),
                _ => (right, 0.0),
            };
            yield return After(ref at, "H", LetterSize, down);
            if (count != "")
                yield return After(ref at, count, SmallLetterSize, down + Low);
            if (side is Side.Right)
                right = at;
        }

        if (atom.Mass != 0)
            yield return Before(ref left, $"{atom.Mass}", SmallLetterSize, -Low);
        if (SignsOf(atom) is { Length: > 0 } signs)
            yield return After(ref right, signs, SmallLetterSize, -Low);

        DrawnLetters After(ref double x, string text, double size, double down)
        {
            var letters = new DrawnLetters(text, x + DrawnLetters.WidthOf(text, size) / 2, atom.Y + down, size);
            x += letters.Width;
            return letters;
        }

        DrawnLetters Before(ref double x, string text, double size, double down)
        {
            x -= DrawnLetters.WidthOf(text, size);
            return new(text, x + DrawnLetters.WidthOf(text, size) / 2, atom.Y + down, size);
        }
    }

    // How far a small number is under the middle of the line.
    private const double Low = 0.14;

    private static string SignsOf(MoleculeAtom atom)
    {
        var sign = atom.Charge > 0 ? "+" : "−";
        var charge = Math.Abs(atom.Charge) switch { 0 => "", 1 => sign, var many => many + sign };
        return new string('•', atom.Unpaired) + charge;
    }

    private enum Side
    {
        Right,
        Left,
        Below,
        Above,
    }

    private Side FreeSide(int number)
    {
        var atom = _molecule.Atoms[number];
        var bonds = _molecule.NeighboursOf(number).Select(other => _molecule.Atoms[other])
            .Select(other => Math.Atan2(other.Y - atom.Y, other.X - atom.X)).ToList();

        // Alone it is written as everyone knows it: H2O, but CH4 and NH3.
        if (bonds.Count == 0)
            return atom.Element is "O" or "S" or "Se" or "F" or "Cl" or "Br" or "I" ? Side.Left : Side.Right;

        // On the line where there is room for it, which looks best.
        const double enough = Math.PI / 3 - 0.05;
        return RoomAt(0) >= enough ? Side.Right
            : RoomAt(Math.PI) >= enough ? Side.Left
            : new (Side Side, double Room)[]
                {
                    (Side.Below, RoomAt(Math.PI / 2)), (Side.Above, RoomAt(-Math.PI / 2)),
                    (Side.Right, RoomAt(0)), (Side.Left, RoomAt(Math.PI)),
                }.MaxBy(side => side.Room).Side;

        double RoomAt(double angle) => bonds.Min(bond => Math.Abs(Math.IEEERemainder(bond - angle, 2 * Math.PI)));
    }

    // Bonds

    private void Draw(MoleculeBond bond)
    {
        var (from, to) = (_molecule.Atoms[bond.From], _molecule.Atoms[bond.To]);
        var length = from.DistanceTo(to.X, to.Y);
        if (length < 1e-6)
            return;

        var (alongX, alongY) = ((to.X - from.X) / length, (to.Y - from.Y) / length);
        var start = EdgeOf(bond.From, alongX, alongY);
        var end = length - EdgeOf(bond.To, -alongX, -alongY);
        if (end <= start)
            return;

        switch (bond)
        {
            case { Side: BondSide.Front }:
                var (tip, one, other) = (At(start, 0), At(end, HalfWedge), At(end, -HalfWedge));
                _wedges.Add(new(tip.X, tip.Y, one.X, one.Y, other.X, other.Y));
                break;

            case { Side: BondSide.Back }:
                for (var i = 1; i <= Dashes; i++)
                {
                    var part = (double)i / Dashes;
                    var (left, right) = (At(start + (end - start) * part, HalfWedge * part), At(start + (end - start) * part, -HalfWedge * part));
                    _lines.Add(new(left.X, left.Y, right.X, right.Y));
                }
                break;

            case { Order: 2 } when InnerSide(bond) is var side && side != 0:
                Line(0, 0);
                Line(side * Apart, Shorter);
                break;

            case { Order: 2 }:
                Line(Apart / 2, 0);
                Line(-Apart / 2, 0);
                break;

            case { Order: 3 }:
                Line(0, 0);
                Line(Apart, 0);
                Line(-Apart, 0);
                break;

            default:
                Line(0, 0);
                break;
        }

        // A place so far along the bond, and so far beside it.
        (double X, double Y) At(double along, double beside) =>
            (from.X + alongX * along - alongY * beside, from.Y + alongY * along + alongX * beside);

        // One end that has letters is short enough already.
        void Line(double beside, double shorter)
        {
            var (a, b) = (At(start > 0 ? start : shorter, beside), At(end < length ? end : length - shorter, beside));
            _lines.Add(new(a.X, a.Y, b.X, b.Y));
        }
    }

    // Where a line that leaves an atom comes out of its letters.
    private double EdgeOf(int atom, double alongX, double alongY)
    {
        var (x, y) = (_molecule.Atoms[atom].X, _molecule.Atoms[atom].Y);
        var edge = 0.0;
        foreach (var letters in _lettersOf[atom].OrderBy(letters => Math.Abs(letters.X - x) + Math.Abs(letters.Y - y)))
        {
            var (acrossIn, acrossOut) = Within(letters.X - x, letters.Width / 2 + Air / 2, alongX);
            var (downIn, downOut) = Within(letters.Y - y, letters.Size * Capital / 2 + Air, alongY);
            var (goesIn, comesOut) = (Math.Max(acrossIn, downIn), Math.Min(acrossOut, downOut));
            if (goesIn < comesOut && comesOut > edge && goesIn <= edge + Air)
                edge = comesOut;
        }

        return edge;

        // From where to where a line is within a band so wide.
        static (double In, double Out) Within(double middle, double half, double step) =>
            Math.Abs(step) < 1e-9
                ? Math.Abs(middle) < half ? (double.NegativeInfinity, double.PositiveInfinity) : (1, -1)
                : (Math.Min((middle - half) / step, (middle + half) / step), Math.Max((middle - half) / step, (middle + half) / step));
    }

    // On which side of the bond its second line goes: inside the ring, or to
    // where the atoms go on. 0 is for one that ends here, such as C=O, whose
    // two lines are alike.
    private int InnerSide(MoleculeBond bond)
    {
        var (from, to) = (_molecule.Atoms[bond.From], _molecule.Atoms[bond.To]);
        var ring = RingOf(bond);
        var others = ring.Count > 0
            ? ring
            : _molecule.NeighboursOf(bond.From).Count() == 1 || _molecule.NeighboursOf(bond.To).Count() == 1
                ? []
                : _molecule.NeighboursOf(bond.From).Concat(_molecule.NeighboursOf(bond.To)).ToList();

        var sum = others.Where(atom => atom != bond.From && atom != bond.To).Select(atom => _molecule.Atoms[atom])
            .Sum(atom => (to.X - from.X) * (atom.Y - from.Y) - (to.Y - from.Y) * (atom.X - from.X));
        return Math.Abs(sum) < 0.1 ? 0 : Math.Sign(sum);
    }

    // The atoms of the smallest ring the bond is part of, or none.
    private List<int> RingOf(MoleculeBond bond)
    {
        var cameFrom = new Dictionary<int, int> { [bond.From] = bond.From };
        var next = new Queue<int>([bond.From]);
        while (next.TryDequeue(out var atom))
        {
            foreach (var other in _molecule.NeighboursOf(atom))
            {
                if ((atom == bond.From && other == bond.To) || !cameFrom.TryAdd(other, atom))
                    continue;
                if (other != bond.To)
                {
                    next.Enqueue(other);
                    continue;
                }

                var ring = new List<int> { other };
                while (ring[^1] != bond.From)
                    ring.Add(cameFrom[ring[^1]]);
                return ring;
            }
        }

        return [];
    }
}

public readonly record struct DrawnLine(double X1, double Y1, double X2, double Y2);

/// <summary>A solid triangle, with its tip first.</summary>
public readonly record struct DrawnWedge(double X1, double Y1, double X2, double Y2, double X3, double Y3);

/// <param name="X">Its middle.</param>
/// <param name="Y">The middle of its capitals.</param>
public readonly record struct DrawnLetters(string Text, double X, double Y, double Size)
{
    public double Width => WidthOf(Text, Size);

    // The view model has no font to measure with. These are Inter's, near enough.
    internal static double WidthOf(string text, double size) => size * text.Sum(letter => letter switch
    {
        'I' or 'l' or 'i' => 0.27,
        'r' => 0.38,
        'N' or 'O' or 'H' => 0.76,
        'C' => 0.73,
        >= 'A' and <= 'Z' => 0.66,
        '•' => 0.45,
        _ => 0.62,
    });
}
