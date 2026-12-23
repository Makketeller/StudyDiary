// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The symbol panel beside the writing sheet (DESIGN §10): whether it is open,
/// and which symbols it shows. The diary has one, so it stays as it was left
/// from one entry to the next.
/// </summary>
public sealed class SymbolsViewModel : ViewModelBase
{
    private bool _isOpen;
    private string _words = "";
    private IReadOnlyList<SymbolGroup> _groups = SymbolGroup.All;

    public bool IsOpen
    {
        get => _isOpen;
        set => SetField(ref _isOpen, value);
    }

    /// <summary>
    /// What to look for: each word begins a word of a symbol's name, or a
    /// command in its LaTeX.
    /// </summary>
    public string Words
    {
        get => _words;
        set
        {
            if (!SetField(ref _words, value ?? ""))
                return;

            Groups = Find(_words.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            OnPropertyChanged(nameof(FindsNothing));
        }
    }

    /// <summary>All of them under their headings, or one group of what was found.</summary>
    public IReadOnlyList<SymbolGroup> Groups
    {
        get => _groups;
        private set => SetField(ref _groups, value);
    }

    public bool FindsNothing => Groups.Count == 0;

    /// <summary>What the Enter key takes: the best match, once something is looked for.</summary>
    public Symbol? BestMatch => string.IsNullOrWhiteSpace(Words) ? null : Groups.FirstOrDefault()?.Symbols[0];

    private static IReadOnlyList<SymbolGroup> Find(string[] words)
    {
        if (words.Length == 0)
            return SymbolGroup.All;

        // OrderBy keeps the panel's order among those that match equally well.
        var asTyped = string.Join(' ', words);
        var found = SymbolGroup.All.SelectMany(group => group.Symbols)
            .Where(symbol => words.All(word => IsIn(symbol, word)))
            .OrderBy(symbol => Distance(symbol, asTyped))
            .ToList();

        return found.Count == 0 ? [] : [new("Found", ShowsNames: true, found)];
    }

    private static bool IsIn(Symbol symbol, string word) =>
        symbol.Latex.Contains(@"\" + word.TrimStart('\\'), StringComparison.OrdinalIgnoreCase)
        || $"{symbol.Name} {symbol.AlsoKnownAs}".Split(' ', '-')
            .Any(known => known.StartsWith(word, StringComparison.OrdinalIgnoreCase));

    private static int Distance(Symbol symbol, string typed) =>
        // Capitals count here: \Delta and \delta are two letters.
        symbol.Latex.TrimStart('\\') == typed.TrimStart('\\') ? 0
        : symbol.Name.Equals(typed, StringComparison.OrdinalIgnoreCase) ? 1
        : symbol.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase) ? 2
        : symbol.Latex.TrimStart('\\').StartsWith(typed.TrimStart('\\'), StringComparison.Ordinal) ? 3
        : 4;
}
