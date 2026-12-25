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
    /// <summary>Words of a question that say nothing about which symbol or constant it is.</summary>
    internal static readonly HashSet<string> SmallWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "of", "for", "to", "in", "on", "with", "and", "or", "is", "it", "that", "this",
        "how", "what", "do", "does", "can", "i", "you", "my", "me", "write", "make", "get", "type", "draw",
        "want", "need", "find", "show", "latex", "code", "command", "symbol", "sign",
    };

    private static readonly IReadOnlyList<Symbol> EverySymbol = [.. SymbolGroup.All.SelectMany(group => group.Symbols)];

    private static readonly HashSet<Symbol> WiderSymbols = [.. SymbolGroup.Wider.SelectMany(group => group.Symbols)];

    // One letter begins hundreds of names. Drawing them all would hold up the
    // next letter, and nobody looks through that many.
    private const int MostFound = 40;

    // Enough for the right one to be there nearly always, and few enough to see at once.
    private const int MostAlike = 6;

    // Smaller than this part of the place to draw in, a drawing is a dot.
    private const double SmallMark = 0.05;

    private bool _isOpen;
    private string _words = "";
    private bool _showsAll;
    private bool _isDrawing;
    private IReadOnlyList<IReadOnlyList<InkPoint>> _strokes = [];
    private IReadOnlyList<SymbolGroup> _groups = SymbolGroup.Everyday;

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

            if (IsSearching)
                IsDrawing = false;
            Look();
            OnPropertyChanged(nameof(FindsNothing));
            OnPropertyChanged(nameof(IsSearching));
            OnPropertyChanged(nameof(ShowsMoreButton));
        }
    }

    public bool IsSearching => !string.IsNullOrWhiteSpace(Words);

    /// <summary>
    /// Whether the panel goes on after the everyday symbols. The search finds
    /// the rest either way.
    /// </summary>
    public bool ShowsAll
    {
        get => _showsAll;
        set
        {
            if (!SetField(ref _showsAll, value))
                return;

            Look();
            OnPropertyChanged(nameof(ShowsAllText));
        }
    }

    public string ShowsAllText => ShowsAll
        ? "Show only the everyday symbols"
        : $"Show {SymbolGroup.Wider.Sum(group => group.Symbols.Count)} more symbols";

    /// <summary>
    /// Whether there is a place to draw a symbol in. It takes the place of the
    /// words: looking for one thing in two ways at once would only confuse.
    /// </summary>
    public bool IsDrawing
    {
        get => _isDrawing;
        set
        {
            if (!SetField(ref _isDrawing, value))
                return;

            if (value)
            {
                Words = "";
                // Read while the first stroke is drawn, so that nobody waits.
                _ = Task.Run(() => SymbolDrawings.All);
            }

            ClearDrawing();
        }
    }

    /// <summary>What has been drawn, stroke by stroke.</summary>
    public IReadOnlyList<IReadOnlyList<InkPoint>> Strokes
    {
        get => _strokes;
        private set
        {
            if (!SetField(ref _strokes, value))
                return;

            Look();
            OnPropertyChanged(nameof(HasStrokes));
            OnPropertyChanged(nameof(KnownByDrawing));
            OnPropertyChanged(nameof(ShowsMoreButton));
        }
    }

    public bool HasStrokes => Strokes.Count > 0;

    /// <summary>
    /// How much of the panel can be drawn, for when the right symbol is not
    /// among the closest. Empty until then: counting has to read the examples.
    /// </summary>
    public string KnownByDrawing => !HasStrokes ? ""
        : $"Drawing knows {SymbolDrawings.All.Symbols.Count()} of the {EverySymbol.Count} symbols.";

    /// <summary>Nothing to offer more of while something is looked for.</summary>
    public bool ShowsMoreButton => !IsSearching && !HasStrokes;

    /// <summary>The symbols under their headings, or one group of what was found.</summary>
    public IReadOnlyList<SymbolGroup> Groups
    {
        get => _groups;
        private set => SetField(ref _groups, value);
    }

    public bool FindsNothing => Groups.Count == 0;

    /// <summary>What the Enter key takes: the best match, once something is looked for.</summary>
    public Symbol? BestMatch => !IsSearching ? null : Groups.FirstOrDefault()?.Symbols[0];

    /// <param name="stroke">Its points, where the place to draw in is 1 wide.</param>
    public void AddStroke(IReadOnlyList<InkPoint> stroke) => Strokes = [.. Strokes, stroke];

    public void UndoStroke() => Strokes = [.. Strokes.SkipLast(1)];

    public void ClearDrawing()
    {
        if (HasStrokes)
            Strokes = [];
    }

    private void Look()
    {
        if (HasStrokes)
        {
            Groups = [new("Closest to your drawing", ShowsNames: true,
                SymbolDrawings.All.ClosestTo(Strokes, MostAlike, IsSmallMark(Strokes)))];
            return;
        }

        var words = Words.Split([' ', '?', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Groups = words.Length > 0 ? Find(words) : ShowsAll ? SymbolGroup.All : SymbolGroup.Everyday;
    }

    private static bool IsSmallMark(IReadOnlyList<IReadOnlyList<InkPoint>> strokes)
    {
        var points = strokes.SelectMany(stroke => stroke).ToList();

        return points.Max(point => point.X) - points.Min(point => point.X) < SmallMark
            && points.Max(point => point.Y) - points.Min(point => point.Y) < SmallMark;
    }

    private static IReadOnlyList<SymbolGroup> Find(string[] words)
    {
        var found = WithAll(words);

        // A question, such as "how do I write a system of equations?"
        if (found.Count == 0)
        {
            words = [.. words.Where(word => !SmallWords.Contains(word))];
            found = words.Length == 0 ? [] : WithAll(words);
        }

        if (found.Count == 0 && words.Length > 1)
            found = WithMost(words);

        return found.Count == 0 ? []
            : found.Count <= MostFound ? [new("Found", ShowsNames: true, found)]
            : [new($"The {MostFound} closest of {found.Count}", ShowsNames: true, found[..MostFound])];
    }

    // The exact name or command comes first, then the everyday symbols. OrderBy
    // keeps the panel's order among those that match equally well.
    private static List<Symbol> WithAll(string[] words) =>
        [.. EverySymbol.Where(symbol => words.All(word => IsIn(symbol, word)))
            .Select(symbol => (Symbol: symbol, Distance: Distance(symbol, string.Join(' ', words))))
            .OrderBy(found => found.Distance < 2 ? found.Distance : 2)
            .ThenBy(found => WiderSymbols.Contains(found.Symbol))
            .ThenBy(found => found.Distance)
            .Select(found => found.Symbol)];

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
            .Any(known => known.StartsWith(word.TrimStart('\\'), StringComparison.OrdinalIgnoreCase)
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
