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
    /// <summary>Words of a question that say nothing about which symbol it is.</summary>
    private static readonly HashSet<string> SmallWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "of", "for", "to", "in", "on", "with", "and", "or", "is", "it", "that", "this",
        "how", "what", "do", "does", "can", "i", "you", "my", "me", "write", "make", "get", "type", "draw",
        "want", "need", "find", "show", "latex", "code", "command", "symbol", "sign",
    };

    private static readonly IReadOnlyList<Symbol> EverySymbol = [.. SymbolGroup.All.SelectMany(group => group.Symbols)];

    private bool _isOpen;
    private string _words = "";
    private IReadOnlyList<SymbolGroup> _groups = SymbolGroup.All;

    public bool IsOpen
    {
        get => _isOpen;
        set => SetField(ref _isOpen, value);
    }

    /// <summary>
    /// What to look for, as a search or as a question: each word begins a word
    /// of a symbol's name, or a command in its LaTeX. When no symbol has them
    /// all, those that have the most of them are found.
    /// </summary>
    public string Words
    {
        get => _words;
        set
        {
            if (!SetField(ref _words, value ?? ""))
                return;

            Groups = Find(_words.Split([' ', '?', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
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

        var found = WithAll(words);

        // A question, such as "how do I write a system of equations?"
        if (found.Count == 0)
        {
            words = [.. words.Where(word => !SmallWords.Contains(word))];
            found = words.Length == 0 ? [] : WithAll(words);
        }

        if (found.Count == 0 && words.Length > 1)
            found = WithMost(words);

        return found.Count == 0 ? [] : [new("Found", ShowsNames: true, found)];
    }

    // OrderBy keeps the panel's order among those that match equally well.
    private static List<Symbol> WithAll(string[] words) =>
        [.. EverySymbol.Where(symbol => words.All(word => IsIn(symbol, word)))
            .OrderBy(symbol => Distance(symbol, string.Join(' ', words)))];

    private static List<Symbol> WithMost(string[] words)
    {
        // The letters in "n choose k" begin too many names to say anything.
        words = [.. words.Where(word => word.Length > 1)];
        var counted = EverySymbol.Select(symbol => (Symbol: symbol, Count: words.Count(word => IsIn(symbol, word)))).ToList();
        var most = counted.Max(each => each.Count);

        return most == 0 ? [] : [.. counted.Where(each => each.Count == most).Select(each => each.Symbol)];
    }

    private static bool IsIn(Symbol symbol, string word) =>
        symbol.Latex.Contains(@"\" + word.TrimStart('\\'), StringComparison.OrdinalIgnoreCase)
        || $"{symbol.Name} {symbol.AlsoKnownAs}".Split(' ', '-')
            .Any(known => known.StartsWith(word, StringComparison.OrdinalIgnoreCase)
                // "equations" finds "equation".
                || word.Length > 3 && word.Equals(known + "s", StringComparison.OrdinalIgnoreCase));

    private static int Distance(Symbol symbol, string typed) =>
        // Capitals count here: \Delta and \delta are two letters.
        symbol.Latex.TrimStart('\\') == typed.TrimStart('\\') ? 0
        : symbol.Name.Equals(typed, StringComparison.OrdinalIgnoreCase) ? 1
        : symbol.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase) ? 2
        : symbol.Latex.TrimStart('\\').StartsWith(typed.TrimStart('\\'), StringComparison.Ordinal) ? 3
        : 4;
}
