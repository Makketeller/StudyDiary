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

/// <summary>Draws a field as colours, with lines through places of the same height.</summary>
internal sealed class MapPainter(
    FieldPlot plot, PixelPicture pixels, double scale, DrawingContext context, GraphInk ink, Rect room, GraphNames names, bool isBare)
    : GraphPainter(context, ink, room, names, isBare)
{
    public override Func<Point, Point?>? Paint()
    {
        var colours = Ink.Fields.For(plot);
        var marks = plot.ColourMarks(MarksIn(Room.Height));
        if (AreaInside(about => GraphMarks.Between(plot.Bottom, plot.Top, about), marks) is not { } inside)
            return null;

        var frame = new Frame(inside, plot.Left, plot.Right, plot.Bottom, plot.Top).Round();
        var area = frame.Area;
        var size = new PixelSize((int)Math.Max(1, Math.Round(area.Width * scale)), (int)Math.Max(1, Math.Round(area.Height * scale)));
        DrawPixels(pixels.Show(size, (plot, colours), (dots, width, height) => MapDrawing.Draw(dots, width, height, plot, colours)), area);

        if (!plot.Contours.IsEmpty)
        {
            var lines = new StreamGeometry();
            using (var pencil = lines.Open())
            {
                foreach (var (from, to) in plot.Contours)
                {
                    pencil.BeginFigure(new(frame.X(from.X), frame.Y(from.Y)), isFilled: false);
                    pencil.LineTo(new(frame.X(to.X), frame.Y(to.Y)));
                    pencil.EndFigure(isClosed: false);
                }
            }

            using (Context.PushOpacity(0.5))
                Context.DrawGeometry(null, new Pen(Ink.Text), lines);
        }

        if (IsBare)
            return null;

        DrawEdges(
            frame, GraphMarks.Between(plot.Left, plot.Right, MarksAlong(area.Width)),
            GraphMarks.Between(plot.Bottom, plot.Top, MarksIn(area.Height)), hasGrid: false);
        DrawScale(area, colours, plot.FirstColour, plot.LastColour, marks);
        return frame.PlaceAt;
    }
}
