// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>Collects the points of a curve in lines, a new one after each gap.</summary>
/// <param name="nearestX">Points nearer to the last one than this, along x and along y, are left out.</param>
internal sealed class GraphLines(double nearestX = 0, double nearestY = 0)
{
    private readonly ImmutableArray<ImmutableArray<GraphPoint>>.Builder _lines = ImmutableArray.CreateBuilder<ImmutableArray<GraphPoint>>();
    private readonly ImmutableArray<GraphPoint>.Builder _line = ImmutableArray.CreateBuilder<GraphPoint>();
    private GraphPoint? _leftOut;

    public void Add(GraphPoint point)
    {
        if (_line.Count > 0 && Math.Abs(point.X - _line[^1].X) < nearestX && Math.Abs(point.Y - _line[^1].Y) < nearestY)
        {
            _leftOut = point;
            return;
        }

        _line.Add(point);
        _leftOut = null;
    }

    public void End()
    {
        // The line goes to its very end.
        if (_leftOut is { } last)
            _line.Add(last);
        if (_line.Count > 1)
            _lines.Add(_line.ToImmutable());
        _line.Clear();
        _leftOut = null;
    }

    public ImmutableArray<ImmutableArray<GraphPoint>> All()
    {
        End();
        return _lines.ToImmutable();
    }
}
