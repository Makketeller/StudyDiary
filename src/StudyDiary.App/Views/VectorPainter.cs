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

/// <summary>Draws a field of vectors, one in the middle of every small square.</summary>
internal sealed class VectorPainter(VectorPlot plot, DrawingContext context, GraphInk ink, Rect room, GraphNames names, bool isBare)
    : GraphPainter(context, ink, room, names, isBare)
{
    public override Func<Point, Point?>? Paint()
    {
        var marks = plot.StrengthMarks(MarksIn(Room.Height));
        if (AreaInside(about => GraphMarks.Between(plot.Bottom, plot.Top, about), marks) is not { } inside)
            return null;

        var frame = new Frame(inside, plot.Left, plot.Right, plot.Bottom, plot.Top).Round();
        var area = frame.Area;
        if (!IsBare)
        {
            DrawEdges(
                frame, GraphMarks.Between(plot.Left, plot.Right, MarksAlong(area.Width)),
                GraphMarks.Between(plot.Bottom, plot.Top, MarksIn(area.Height)), hasGrid: true);
            DrawScale(area, Ink.Fields.Strength, 0, plot.Strongest, marks);
        }

        var square = IsBare ? 15.0 : 26.0;
        var (columns, rows) = ((int)Math.Max(3, Math.Round(area.Width / square)), (int)Math.Max(3, Math.Round(area.Height / square)));
        var half = 0.4 * Math.Min(area.Width / columns, area.Height / rows);
        // One pen for each colour and not for each vector.
        var pens = new Dictionary<uint, Pen>();
        foreach (var vector in plot.Vectors(columns, rows))
        {
            var colour = GraphColours.At(Ink.Fields.Strength, vector.Strength / plot.Strongest);
            if (!pens.TryGetValue(colour, out var pen))
                pens[colour] = pen = new Pen(new SolidColorBrush(Color.FromUInt32(colour)), IsBare ? 1.4 : 1.8, lineCap: PenLineCap.Round);

            // Its direction in the picture, where x and y may be drawn to different scales.
            var angle = Math.Atan2(
                -vector.Y / (plot.Top - plot.Bottom) * area.Height, vector.X / (plot.Right - plot.Left) * area.Width);
            var middle = new Point(frame.X(vector.At.X), frame.Y(vector.At.Y));
            var along = new Point(half * Math.Cos(angle), half * Math.Sin(angle));
            Context.DrawLine(pen, middle - along, middle + along);
            DrawHead(pen, middle + along, angle, 0.65 * half);
        }

        return frame.PlaceAt;
    }
}
