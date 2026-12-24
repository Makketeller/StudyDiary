// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SymbolDrawingsShould
{
    // Drawings by other hands than the examples', or at least other tries.
    private static readonly IReadOnlyList<(string Latex, IReadOnlyList<IReadOnlyList<InkPoint>> Strokes)> Unseen =
        [.. File.ReadLines(Path.Combine(AppContext.BaseDirectory, "unseen-drawings.txt"))
            .Where(line => !line.StartsWith('#'))
            .Select(line => line.Split('\t'))
            .Select(parts => (parts[0], SymbolDrawings.ReadDrawing(parts[1])))];

    // 97 of 100 when this was written. Fewer means that something in the
    // matching has gone wrong, which no single drawing would show.
    [Fact]
    public void HaveTheRightSymbolAmongTheClosestNearlyAlways()
    {
        var found = Unseen.AsParallel().Count(drawing =>
            SymbolDrawings.All.ClosestTo(drawing.Strokes, 8).Any(symbol => symbol.Latex == drawing.Latex));

        Assert.InRange(found / (double)Unseen.Count, 0.95, 1);
    }

    [Fact]
    public void TakeASmallMarkForADot()
    {
        IReadOnlyList<IReadOnlyList<InkPoint>> mark = [[new(0.5, 0.5), new(0.51, 0.5), new(0.5, 0.51)]];

        Assert.Equal(@"\cdot", SymbolDrawings.All.ClosestTo(mark, 8, isSmallMark: true)[0].Latex);
    }

    [Fact]
    public void KnowEachSymbolOnce()
    {
        var symbols = SymbolDrawings.All.Symbols.ToList();

        Assert.InRange(symbols.Count, 500, 1000);
        Assert.Equal(symbols.Distinct(), symbols);
    }
}
