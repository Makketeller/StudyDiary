// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The sheet for a drawn molecule (DESIGN §9): find one by its name, paste its
/// SMILES code, or put it together, and change what was found. Made by a
/// writing sheet, which learns of the molecule only when the user is done.
/// </summary>
public sealed class MoleculeViewModel : ViewModelBase
{
    // As many as can be seen at once under the search box.
    private const int MostFound = 6;

    private const string OfItsCode = "The molecule with this code";

    private readonly Action<string, string> _done;
    private readonly Action _cancelled;
    private readonly Stack<Drawn> _before = new();

    private Drawn _drawn = new(Molecule.Empty, null, "");
    private string _words = "";
    private IReadOnlyList<MoleculeChoice> _found = [];
    private string? _problem;
    private int? _atom;
    private int? _bond;

    /// <param name="done">Gets what to call the molecule, and its SMILES code.</param>
    internal MoleculeViewModel(Action<string, string> done, Action cancelled)
    {
        _done = done;
        _cancelled = cancelled;
    }

    /// <summary>The same to change one that is in the entry already.</summary>
    internal MoleculeViewModel(MoleculePart part, Action<string, string> done, Action cancelled)
        : this(done, cancelled)
    {
        // One that can't be read would not have been drawn, and so not chosen.
        if (MoleculeReader.Read(part.Code).Molecule is { } molecule)
            _drawn = new(molecule, part.Code, part.Label);
    }

    // What is on the page. The code is the one it was found by, or null for one
    // put together here, whose code is made when it is needed.
    private sealed record Drawn(Molecule Molecule, string? Code, string Name);

    // Finding

    /// <summary>A name, or a SMILES code.</summary>
    public string Words
    {
        get => _words;
        set
        {
            if (!SetField(ref _words, value ?? ""))
                return;

            Found = Find();
            OnPropertyChanged(nameof(IsSearching));
            OnPropertyChanged(nameof(NothingFound));
        }
    }

    public bool IsSearching => !string.IsNullOrWhiteSpace(Words);

    public IReadOnlyList<MoleculeChoice> Found
    {
        get => _found;
        private set => SetField(ref _found, value);
    }

    /// <summary>What to do when there is no such molecule, or null.</summary>
    public string? NothingFound => !IsSearching || Found.Count > 0 ? null
        : LooksLikeCode(Words) ? $"This code can't be drawn. {MoleculeReader.Read(Words).Problem}"
        : "No molecule by that name here. You can paste its SMILES code, which Wikipedia has for most, or put it together below.";

    private IReadOnlyList<MoleculeChoice> Find()
    {
        var known = KnownMolecule.Find(Words, MostFound);
        var found = known.Select(match => new MoleculeChoice(
            match.Molecule.Name, match.ByName, FormulaOf(match.Molecule.Code), match.Molecule.Code)).ToList();

        // Short codes such as CO are the beginnings of names too, so a name goes
        // first. But "C1CCCCC1" is nobody's name.
        if ((found.Count == 0 || LooksLikeCode(Words)) && MoleculeReader.Read(Words).Molecule is { } molecule)
        {
            var code = Words.Trim();
            var name = KnownMolecule.WithCode(MoleculeReader.CodeFor(code))?.Name;
            found.Insert(0, new(name ?? OfItsCode, null, MoleculeFormula.ToShow(molecule), code));
        }

        return found;

        static string FormulaOf(string code) =>
            MoleculeReader.Read(code).Molecule is { } molecule ? MoleculeFormula.ToShow(molecule) : "";
    }

    // Names have hyphens, brackets and numbers too, but not these.
    private static bool LooksLikeCode(string words) => !words.Trim().Contains(' ') && words.Any(letter => letter is '=' or '#' or '@' or '/' or '\\')
        || words.Contains("C(", StringComparison.Ordinal) || words.Contains("C1", StringComparison.Ordinal) || words.Contains("c1", StringComparison.Ordinal);

    public void Take(MoleculeChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        var reading = MoleculeReader.Read(choice.Code);
        if (reading.Molecule is not { } molecule)
        {
            // Every one in the list can be drawn, so it is the app that is broken.
            Words = "";
            Problem = reading.Problem;
            return;
        }

        Show(new(molecule, choice.Code, choice.Name == OfItsCode ? "" : choice.Name));
        Words = "";
    }

    /// <summary>What the Enter key does while searching.</summary>
    public void TakeBest()
    {
        if (Found.Count > 0)
            Take(Found[0]);
    }

    // The page

    public Molecule Molecule => _drawn.Molecule;

    public bool IsEmpty => Molecule.IsEmpty;

    /// <summary>Its name, when it is a molecule the app knows.</summary>
    public string Name => _drawn.Name;

    public string Formula => MoleculeFormula.ToShow(Molecule);

    /// <summary>Why the last step could not be done, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    /// <summary>The atom that was clicked, by its number, or null.</summary>
    public int? Atom => _atom;

    /// <summary>The bond that was clicked, by its number, or null.</summary>
    public int? Bond => _bond;

    public bool HasAtom => Atom is not null;

    public bool HasBond => Bond is not null;

    public bool HasNothingChosen => !IsEmpty && !HasAtom && !HasBond;

    public string AddTitle => Atom is { } atom ? $"Add to this {MoleculeBuilding.NameOf(Molecule.Atoms[atom].Element)}" : "";

    /// <summary>Which element the chosen atom is, or null.</summary>
    public string? Element => Atom is { } atom ? Molecule.Atoms[atom].Element : null;

    public IReadOnlyList<ElementChoice> Elements =>
        [.. MoleculeBuilding.Elements.Select(element => new ElementChoice(element, MoleculeBuilding.NameOf(element), element == Element))];

    public void ChooseAtom(int atom) => Choose(atom, null);

    public void ChooseBond(int bond) => Choose(null, bond);

    public void ChooseNothing() => Choose(null, null);

    /// <summary>
    /// Goes to the atom or bond beside the chosen one. False when there is none
    /// that way.
    /// </summary>
    /// <param name="right">1 to the right, -1 to the left, 0 straight up or down.</param>
    /// <param name="down">1 down and -1 up.</param>
    public bool ChooseBeside(int right, int down)
    {
        var (atom, bond) = Molecule.Beside(Atom, Bond, right, down);
        if (atom is null && bond is null)
            return false;

        Choose(atom, bond);
        return true;
    }

    private void Choose(int? atom, int? bond)
    {
        (_atom, _bond) = (atom, bond);
        Problem = null;
        SayAll();
    }

    // Building. Each does nothing when there is nothing chosen to do it to.

    /// <summary>On an empty page it is the first piece, and else goes to the chosen atom or bond.</summary>
    public void Add(MoleculePiece piece)
    {
        if (IsEmpty)
            Show(Built(MoleculeBuilding.Start(piece)));
        else if (Atom is { } atom)
            Do(MoleculeBuilding.Add(Molecule, atom, piece));
        else if (Bond is { } bond)
            Do(MoleculeBuilding.AddRing(Molecule, bond, piece));
    }

    public void ChangeTo(string element)
    {
        if (Atom is { } atom)
            Do(MoleculeBuilding.Change(Molecule, atom, element));
    }

    public void MakeSingle() => ChangeBond(1);

    public void MakeDouble() => ChangeBond(2);

    public void MakeTriple() => ChangeBond(3);

    private void ChangeBond(int order)
    {
        if (Bond is { } bond)
            Do(MoleculeBuilding.ChangeBond(Molecule, bond, order));
    }

    public void TiltToFront() => Tilt(BondSide.Front);

    public void TiltToBack() => Tilt(BondSide.Back);

    private void Tilt(BondSide side)
    {
        if (Bond is { } bond)
            Do(MoleculeBuilding.Tilt(Molecule, bond, side));
    }

    /// <summary>Takes the chosen atom away with its bonds, or the chosen bond.</summary>
    public void Remove()
    {
        var left = Atom is { } atom ? MoleculeBuilding.Remove(Molecule, atom)
            : Bond is { } bond ? MoleculeBuilding.RemoveBond(Molecule, bond)
            : null;
        if (left is not null)
            Show(Built(left));
    }

    public void Clear()
    {
        if (!IsEmpty)
            Show(new(Molecule.Empty, null, ""));
    }

    public bool CanUndo => _before.Count > 0;

    public void Undo()
    {
        if (!_before.TryPop(out var before))
            return;

        _drawn = before;
        Choose(null, null);
    }

    private void Do(BuiltMolecule built)
    {
        if (built.Molecule is not { } molecule)
        {
            Problem = built.Problem;
            return;
        }

        // The numbers of the atoms stay, so what was chosen still is.
        var (atom, bond) = (Atom, Bond);
        Show(Built(built.IsCrowded ? MoleculeReader.Arrange(molecule).Molecule ?? molecule : molecule));
        Choose(atom, bond);
    }

    private static Drawn Built(Molecule molecule) =>
        new(molecule, null, KnownMolecule.WithCode(MoleculeReader.CodeFor(molecule))?.Name ?? "");

    private void Show(Drawn next)
    {
        _before.Push(_drawn);
        _drawn = next;
        Choose(null, null);
    }

    private void SayAll()
    {
        foreach (var name in new[]
        {
            nameof(Molecule), nameof(IsEmpty), nameof(Name), nameof(Formula), nameof(Atom), nameof(Bond), nameof(HasAtom),
            nameof(HasBond), nameof(HasNothingChosen), nameof(AddTitle), nameof(Element), nameof(Elements), nameof(CanUndo), nameof(CanFinish),
        })
            OnPropertyChanged(name);
    }

    // Done

    public bool CanFinish => !IsEmpty;

    public void Done()
    {
        if (IsEmpty)
            return;

        if ((_drawn.Code ?? MoleculeReader.CodeFor(Molecule)) is not { } code)
        {
            Problem = "This molecule has no code, so it can't be kept. Change it a little and try again.";
            return;
        }

        _done(Name.Length > 0 ? Name : MoleculeFormula.Of(Molecule), code);
    }

    public void Cancel() => _cancelled();
}

/// <summary>A molecule that was found.</summary>
/// <param name="ByName">Another name, when it was found by that one.</param>
public sealed record MoleculeChoice(string Name, string? ByName, string Formula, string Code);

/// <param name="IsOn">Whether the chosen atom is one.</param>
public sealed record ElementChoice(string Symbol, string Name, bool IsOn);
