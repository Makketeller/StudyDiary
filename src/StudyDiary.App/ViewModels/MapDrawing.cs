// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>Draws a field as a map, dot by dot, with a colour for every height.</summary>
public static class MapDrawing
{
    /// <param name="dots">What to draw into, line by line from the top. 0 where there is no height.</param>
    public static void Draw(Span<uint> dots, int width, int height, FieldPlot plot, ImmutableArray<uint> colours)
    {
        ArgumentNullException.ThrowIfNull(plot);

        for (var y = 0; y < height; y++)
        {
            var (row, up) = CellOf(1 - (y + 0.5) / height, plot.Cells);
            for (var x = 0; x < width; x++)
            {
                var (column, across) = CellOf((x + 0.5) / width, plot.Cells);
                // Between the four corners of its cell, by how near it is to each.
                var low = plot.HeightAt(column, row) * (1 - across) + plot.HeightAt(column + 1, row) * across;
                var high = plot.HeightAt(column, row + 1) * (1 - across) + plot.HeightAt(column + 1, row + 1) * across;
                var value = low * (1 - up) + high * up;
                dots[y * width + x] = double.IsNaN(value) ? 0 : GraphColours.At(colours, plot.ColourOf(value));
            }
        }
    }

    private static (int Cell, double Part) CellOf(double part, int cells)
    {
        var cell = Math.Clamp((int)(part * cells), 0, cells - 1);
        return (cell, part * cells - cell);
    }
}
