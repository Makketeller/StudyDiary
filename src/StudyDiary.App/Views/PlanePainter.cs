// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Draws curves and paths on a grid.</summary>
internal sealed class PlanePainter(PlanePlot plot, DrawingContext context, GraphInk ink, Rect room, GraphNames names, bool isBare)
    : GraphPainter(context, ink, room, names, isBare)
{
    public override Func<Point, Point?>? Paint()
    {
        if (AreaInside(plot.MarksUp) is not { } area)
            return null;

        var frame = new Frame(area, plot.Left, plot.Right, plot.Bottom, plot.Top);
        if (plot.IsRound)
            frame = frame.Wider();
        if (!IsBare)
            DrawEdges(
                frame, plot.MarksAcross(frame.Left, frame.Right, MarksAlong(area.Width)),
                plot.MarksUp(frame.Bottom, frame.Top, MarksIn(area.Height)), hasGrid: true);

        var axis = new Pen(IsBare ? Ink.Grid : Ink.Axis);
        if (plot.HasZeroAcross)
            Context.DrawLine(axis, new(Math.Round(frame.X(0)) + 0.5, area.Top), new(Math.Round(frame.X(0)) + 0.5, area.Bottom));
        if (plot.HasZeroUp)
            Context.DrawLine(axis, new(area.Left, Math.Round(frame.Y(0)) + 0.5), new(area.Right, Math.Round(frame.Y(0)) + 0.5));

        using (Context.PushClip(area.Inflate(GraphInk.Thickness / 2)))
        {
            for (var i = 0; i < plot.Curves.Length; i++)
                DrawLines(plot.Curves[i].Lines, Ink.PenOf(i), Place);

            foreach (var (from, to) in IsBare ? [] : plot.Heads)
            {
                var (before, tip) = (Place(from), Place(to));
                DrawHead(Ink.PenOf(0), tip, Math.Atan2(tip.Y - before.Y, tip.X - before.X), 11);
            }
        }

        return frame.PlaceAt;

        Point Place(GraphPoint point) => new(frame.X(point.X), frame.Y(point.Y));
    }
}
