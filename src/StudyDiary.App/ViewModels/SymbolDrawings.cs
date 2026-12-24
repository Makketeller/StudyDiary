// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Finds the symbols that look most like a drawing (DESIGN §9), by comparing it
/// with example drawings of each. No model and nothing learned: the examples
/// are a file, with where they come from and its own licence at its top.
/// </summary>
public sealed class SymbolDrawings
{
    // A drawing is as like a symbol as it is like these many of its examples.
    // One alone could be a slip of somebody's hand.
    private const int Nearest = 3;

    // A small head start, for when a rare symbol looks much the same.
    private const double Everyday = 0.02;

    private static readonly Lazy<SymbolDrawings> LazyAll = new(() =>
    {
        using var file = typeof(SymbolDrawings).Assembly.GetManifestResourceStream("symbol-drawings.txt")!;
        using var reader = new StreamReader(file);
        return Read(reader);
    });

    private static readonly Symbol Dot = SymbolGroup.Everyday
        .SelectMany(group => group.Symbols).Single(symbol => symbol.Latex == @"\cdot");

    private readonly IReadOnlyList<(Symbol Symbol, double HeadStart, DrawnShape[] Examples)> _known;

    private SymbolDrawings(IReadOnlyList<(Symbol, double, DrawnShape[])> known) => _known = known;

    /// <summary>The app's own examples. Reading them takes a moment the first time.</summary>
    public static SymbolDrawings All => LazyAll.Value;

    /// <summary>The symbols that can be found by drawing them.</summary>
    public IEnumerable<Symbol> Symbols => _known.Select(known => known.Symbol).Append(Dot);

    /// <summary>A symbol's LaTeX, a tab, and its drawings with commas between them, on each line.</summary>
    public static SymbolDrawings Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var everyday = SymbolGroup.Everyday.SelectMany(group => group.Symbols).ToHashSet();
        // Chemistry has a few of the same codes, and nothing to draw.
        var symbols = SymbolGroup.All.SelectMany(group => group.Symbols)
            .Where(symbol => !symbol.IsChemistry).ToDictionary(symbol => symbol.Latex);

        var lines = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith('#'))
                lines.Add(line);
        }

        return new([.. lines.AsParallel().AsOrdered().Select(line =>
        {
            var parts = line.Split('\t');
            var symbol = symbols[parts[0]];
            var examples = parts[1].Split(',').Select(drawing => DrawnShape.Of(ReadDrawing(drawing))).ToArray();
            return (symbol, everyday.Contains(symbol) ? Everyday : 0, examples);
        })]);
    }

    /// <summary>Two letters for each point, and a space between strokes.</summary>
    public static IReadOnlyList<IReadOnlyList<InkPoint>> ReadDrawing(string drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);

        return [.. drawing.Split(' ').Select(stroke => stroke.Chunk(2)
            .Select(point => new InkPoint(ToNumber(point[0]), ToNumber(point[1]))).ToList())];

        static int ToNumber(char letter) => letter switch
        {
            >= 'A' and <= 'Z' => letter - 'A',
            >= 'a' and <= 'z' => letter - 'a' + 26,
            >= '0' and <= '9' => letter - '0' + 52,
            '-' => 62,
            '_' => 63,
            _ => throw new FormatException($"'{letter}' is not a place in a drawing."),
        };
    }

    /// <param name="isSmallMark">
    /// True when the whole drawing is one small mark. Its size is all that tells
    /// a dot from a scribble.
    /// </param>
    public IReadOnlyList<Symbol> ClosestTo(
        IReadOnlyList<IReadOnlyList<InkPoint>> strokes, int count, bool isSmallMark = false)
    {
        var shape = DrawnShape.Of(isSmallMark ? [[new(0, 0)]] : strokes);
        var closest = _known
            .Select(known => (known.Symbol, Likeness: known.HeadStart + known.Examples
                .Select(example => example.LikenessTo(shape))
                .OrderDescending().Take(Nearest).Average()))
            .OrderByDescending(known => known.Likeness)
            .Select(known => known.Symbol);

        return [.. (isSmallMark ? closest.Prepend(Dot) : closest).Take(count)];
    }
}
