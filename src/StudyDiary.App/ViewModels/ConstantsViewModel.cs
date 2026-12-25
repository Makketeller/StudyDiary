// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The panel of physical constants beside the writing sheet (DESIGN §9):
/// whether it is open, which constants it shows, and with how many digits.
/// </summary>
public sealed class ConstantsViewModel : ViewModelBase
{
    private bool _isOpen;
    private string _words = "";
    private bool _isRounded = true;
    private IReadOnlyList<ConstantGroup> _groups;

    public ConstantsViewModel() => _groups = Look();

    public bool IsOpen
    {
        get => _isOpen;
        set => SetField(ref _isOpen, value);
    }

    /// <summary>
    /// What to look for: each word begins a word of a constant's name, or is
    /// its symbol. When none has them all, those with the most are found.
    /// </summary>
    public string Words
    {
        get => _words;
        set
        {
            if (SetField(ref _words, value ?? ""))
                Groups = Look();
        }
    }

    /// <summary>Whether a value has four digits, or all that are known.</summary>
    public bool IsRounded
    {
        get => _isRounded;
        set
        {
            if (!SetField(ref _isRounded, value))
                return;

            Groups = Look();
            OnPropertyChanged(nameof(HasAllDigits));
        }
    }

    public bool HasAllDigits
    {
        get => !IsRounded;
        set => IsRounded = !value;
    }

    /// <summary>The constants under their headings, or one group of what was found.</summary>
    public IReadOnlyList<ConstantGroup> Groups
    {
        get => _groups;
        private set
        {
            if (SetField(ref _groups, value))
                OnPropertyChanged(nameof(FindsNothing));
        }
    }

    public bool FindsNothing => Groups.Count == 0;

    /// <summary>What the Enter key takes: the best match, once something is looked for.</summary>
    public Constant? BestMatch =>
        string.IsNullOrWhiteSpace(Words) ? null : Groups.FirstOrDefault()?.Constants[0].Constant;

    private IReadOnlyList<ConstantGroup> Look()
    {
        var words = Words.Split([' ', '-', '?', ','], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
            return [.. Constant.All.GroupBy(constant => constant.Group).Select(group => new ConstantGroup(group.Key, Rows(group)))];

        var typed = string.Join(' ', words);
        // "What is the mass of the electron?", unless a small word is all there
        // is: "me" is also the symbol of that mass.
        if (words.Any(word => !SymbolsViewModel.SmallWords.Contains(word)))
            words = [.. words.Where(word => !SymbolsViewModel.SmallWords.Contains(word))];

        var counted = Constant.All.Select(constant => (Constant: constant, Count: words.Count(word => IsIn(constant, word)))).ToList();
        var most = counted.Max(each => each.Count);
        if (most == 0)
            return [];

        // OrderBy keeps the panel's order among those that match equally well.
        return [new("Found", Rows(counted.Where(each => each.Count == most).Select(each => each.Constant)
            .OrderBy(constant => PlainSymbol(constant) == typed ? 0
                : constant.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase) ? 1
                : 2)
            // The electron's mass, before its mass in MeV.
            .ThenBy(constant => constant.Name.Count(sign => sign == ' '))))];
    }

    private IReadOnlyList<ConstantRow> Rows(IEnumerable<Constant> constants) =>
        [.. constants.Select(constant => new ConstantRow(constant, IsRounded ? constant.Rounded : constant.Full))];

    private static bool IsIn(Constant constant, string word) =>
        $"{constant.Name} {constant.AlsoKnownAs}".Split(' ', '-').Any(known => known.StartsWith(word, StringComparison.OrdinalIgnoreCase))
        || PlainSymbol(constant).Equals(word.Replace("_", ""), StringComparison.OrdinalIgnoreCase);

    // As it would be typed: "kB" for the Boltzmann constant.
    private static string PlainSymbol(Constant constant) =>
        new([.. constant.Symbol.Replace(@"\mathrm", "").Where(char.IsLetterOrDigit)]);
}

/// <summary>Constants under one heading.</summary>
public sealed record ConstantGroup(string Name, IReadOnlyList<ConstantRow> Constants);

/// <param name="Latex">The constant with as many digits as are asked for.</param>
public sealed record ConstantRow(Constant Constant, string Latex);
