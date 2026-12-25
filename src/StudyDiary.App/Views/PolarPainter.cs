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

/// <summary>Draws curves around a middle, on rings and spokes.</summary>
internal sealed class PolarPainter(PolarPlot plot, DrawingContext context, GraphInk ink, Rect room, GraphNames names, bool isBare)
    : GraphPainter(context, ink, room, names, isBare)
{
    // The numbers of the rings lie between two spokes.
    private const double NumbersAt = 15 * Math.PI / 180;

    public override Func<Point, Point?>? Paint()
    {
        var middle = Room.Center;
        var radius = Math.Min(Room.Width / 2 - (IsBare ? 2 : 34), Room.Height / 2 - (IsBare ? 2 : Line + 4));
        if (radius < Line)
            return null;

        // The numbers of the rings, on nothing: what is behind them is left
        // out, whatever colour the graph lies on.
        var numbers = (IsBare ? [] : plot.Rings).Select(ring =>
        {
            var text = Ink.Number(ring.Text);
            return (Text: text, Place: At(NumbersAt, Far(ring.At)) - new Point(text.Width / 2, text.Height / 2));
        }).ToList();
        foreach (var (text, place) in numbers)
            Context.DrawText(text, place);
        var holes = new GeometryGroup { FillRule = FillRule.NonZero };
        holes.Children.AddRange(numbers.Select(number => new RectangleGeometry(
            new Rect(number.Place, new Size(number.Text.Width, number.Text.Height)).Inflate(new Thickness(2, 0)))));

        var (grid, axis) = (new Pen(Ink.Grid), new Pen(IsBare ? Ink.Grid : Ink.Axis));
        using (Context.PushGeometryClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(Room), holes)))
        {
            foreach (var ring in IsBare ? [] : plot.Rings)
                Context.DrawEllipse(null, ring == plot.Rings[^1] ? axis : grid, middle, Far(ring.At), Far(ring.At));
        }

        for (var degrees = 0; degrees < 360; degrees += IsBare ? 90 : 30)
        {
            var angle = degrees * Math.PI / 180;
            Context.DrawLine(degrees % 90 == 0 ? axis : grid, middle, At(angle, radius));
            if (IsBare)
                continue;

            var text = Ink.Number($"{degrees}°");
            var place = At(angle, radius + 5);
            // Outside the outermost ring, whichever side of the text that is.
            Context.DrawText(text, new(
                place.X - text.Width * (1 - Math.Cos(angle)) / 2, place.Y - text.Height * (1 + Math.Sin(angle)) / 2));
        }

        var inside = new EllipseGeometry(new Rect(middle.X - radius, middle.Y - radius, 2 * radius, 2 * radius).Inflate(1));
        using (Context.PushGeometryClip(new CombinedGeometry(GeometryCombineMode.Exclude, inside, holes)))
        {
            for (var i = 0; i < plot.Curves.Length; i++)
                DrawLines(plot.Curves[i].Lines, Ink.PenOf(i), point => new(middle.X + Far(point.X), middle.Y - Far(point.Y)));
        }

        return point => new((point.X - middle.X) / radius * plot.Radius, (middle.Y - point.Y) / radius * plot.Radius);

        double Far(double distance) => distance / plot.Radius * radius;

        Point At(double angle, double far) => new(middle.X + far * Math.Cos(angle), middle.Y - far * Math.Sin(angle));
    }
}
