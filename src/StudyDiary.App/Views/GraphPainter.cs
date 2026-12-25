// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Draws one kind of plot in the room it gets. What all kinds have in common
/// is here: the numbers at the edge, the names and the scale of colours.
/// </summary>
/// <param name="isBare">Only what the formula draws, for a picture as small as a button.</param>
internal abstract class GraphPainter(DrawingContext context, GraphInk ink, Rect room, GraphNames names, bool isBare)
{
    protected const double Gap = 8;

    private const double BarWidth = 12, BarGap = 14;

    protected DrawingContext Context => context;

    protected GraphInk Ink => ink;

    protected Rect Room => room;

    protected GraphNames Names => names;

    protected bool IsBare => isBare;

    /// <summary>How high a line of text is.</summary>
    protected double Line { get; } = ink.Number("0").Height;

    /// <returns>Which place of the graph a place in the picture is, or null when pointing at it says nothing.</returns>
    public abstract Func<Point, Point?>? Paint();

    /// <summary>The painter for a plot.</summary>
    /// <param name="scale">How many dots of the screen one length is.</param>
    /// <param name="turn">From where a surface is seen, in degrees.</param>
    public static GraphPainter For(
        GraphPlot plot, DrawingContext context, GraphInk ink, Rect room, GraphNames names, PixelPicture pixels, double scale,
        double turn = Graph.FirstTurn, double tilt = Graph.FirstTilt, bool isBare = false) => plot switch
    {
        PlanePlot plane => new PlanePainter(plane, context, ink, room, names, isBare),
        PolarPlot polar => new PolarPainter(polar, context, ink, room, names, isBare),
        FieldPlot { IsSurface: true } field => new SurfacePainter(field, turn, tilt, pixels, scale, context, ink, room, names, isBare),
        FieldPlot field => new MapPainter(field, pixels, scale, context, ink, room, names, isBare),
        VectorPlot vectors => new VectorPainter(vectors, context, ink, room, names, isBare),
        _ => throw new ArgumentOutOfRangeException(nameof(plot), plot, "No painter draws this plot."),
    };

    /// <summary>A part of a plane, and where it is in the picture.</summary>
    protected readonly record struct Frame(Rect Area, double Left, double Right, double Bottom, double Top)
    {
        public double X(double x) => Area.Left + (x - Left) / (Right - Left) * Area.Width;

        public double Y(double y) => Area.Bottom - (y - Bottom) / (Top - Bottom) * Area.Height;

        public Point? PlaceAt(Point point) => Area.Contains(point)
            ? new(Left + (point.X - Area.Left) / Area.Width * (Right - Left), Bottom + (Area.Bottom - point.Y) / Area.Height * (Top - Bottom))
            : null;

        /// <summary>The largest one in the middle of this where a circle is round. One that would be very thin stays as it is.</summary>
        public Frame Round()
        {
            var wide = (Right - Left) / (Top - Bottom);
            if (wide is < 0.4 or > 4)
                return this;

            var size = new Size(Math.Min(Area.Width, Area.Height * wide), Math.Min(Area.Height, Area.Width / wide));
            return this with { Area = Area.CenterRect(new Rect(size)) };
        }

        /// <summary>The same place in the picture, with more of the plane until a circle is round.</summary>
        public Frame Wider()
        {
            var part = (Right - Left) / Area.Width / ((Top - Bottom) / Area.Height);
            return part switch
            {
                < 0.15 or > 6 => this,
                < 1 => this with { Left = Middle(Left, Right) - (Right - Left) / part / 2, Right = Middle(Left, Right) + (Right - Left) / part / 2 },
                _ => this with { Bottom = Middle(Bottom, Top) - (Top - Bottom) * part / 2, Top = Middle(Bottom, Top) + (Top - Bottom) * part / 2 },
            };

            static double Middle(double low, double high) => (low + high) / 2;
        }
    }

    /// <summary>
    /// From the outside in: the names, the numbers, and the graph in what is
    /// left. Null when that is nothing.
    /// </summary>
    /// <param name="up">The numbers going up, about as many as asked for.</param>
    /// <param name="scale">The numbers beside the colours, for a graph that has such a scale.</param>
    protected Rect? AreaInside(Func<int, ImmutableArray<GraphMark>> up, IEnumerable<GraphMark>? scale = null)
    {
        if (isBare)
            return room.Deflate(1);

        var bottom = room.Bottom - (names.Across.Length == 0 ? 0 : Line + Gap / 2) - Line - Gap;
        var top = room.Top + Line / 2;
        var left = room.Left + (names.Up.Length == 0 ? 0 : Line + Gap / 2) + Widest(up(MarksIn(bottom - top))) + Gap;
        // Half of the last number stands out on the right.
        var right = room.Right - (scale is null
            ? 2 * Gap
            : BarGap + BarWidth + Gap + Widest(scale) + (names.Third.Length == 0 ? 0 : Line + Gap / 2));
        return bottom - top < Line || right - left < Line ? null : new Rect(left, top, right - left, bottom - top);

        double Widest(IEnumerable<GraphMark> marks) => marks.Select(mark => ink.Number(mark.Text).Width).DefaultIfEmpty(0).Max();
    }

    /// <summary>How many numbers go beside something so high, with room between them.</summary>
    protected static int MarksIn(double height) => (int)Math.Clamp(height / 50, 2, 8);

    protected static int MarksAlong(double width) => (int)Math.Clamp(width / 60, 2, 10);

    /// <summary>The numbers and the names around a frame, with lines across it or only short ones outside.</summary>
    protected void DrawEdges(Frame frame, ImmutableArray<GraphMark> across, ImmutableArray<GraphMark> up, bool hasGrid)
    {
        var area = frame.Area;
        // Whole pixels, so that a thin line is one pixel and not two pale ones.
        var thin = new Pen(hasGrid ? ink.Grid : ink.Axis);
        foreach (var mark in across)
        {
            var (x, text) = (Math.Round(frame.X(mark.At)) + 0.5, ink.Number(mark.Text));
            context.DrawLine(thin, new(x, hasGrid ? area.Top : area.Bottom), new(x, area.Bottom + (hasGrid ? 0 : Gap / 2)));
            context.DrawText(text, new(
                Math.Clamp(x - text.Width / 2, room.Left, Math.Max(room.Left, room.Right - text.Width)), area.Bottom + Gap / 2));
        }

        var widest = 0.0;
        foreach (var mark in up)
        {
            var (y, text) = (Math.Round(frame.Y(mark.At)) + 0.5, ink.Number(mark.Text));
            context.DrawLine(thin, new(hasGrid ? area.Left : area.Left - Gap / 2, y), new(hasGrid ? area.Right : area.Left, y));
            context.DrawText(text, new(area.Left - Gap - text.Width, y - text.Height / 2));
            widest = Math.Max(widest, text.Width);
        }

        if (names.Across.Length > 0)
        {
            var text = ink.Words(names.Across, ink.Text, room.Width);
            context.DrawText(text, new(
                Math.Clamp(area.Center.X - text.Width / 2, room.Left, Math.Max(room.Left, room.Right - text.Width)), area.Bottom + Gap / 2 + Line));
        }

        if (names.Up.Length > 0)
            DrawUpwards(names.Up, area.Left - Gap - widest - Gap / 2 - Line, area);
    }

    // Beside the graph, to be read from its foot upwards. A name as short as
    // one letter stands upright: a V on its side is a ">".
    private void DrawUpwards(string name, double left, Rect beside)
    {
        var text = ink.Words(name, ink.Text, room.Height);
        if (text.Width <= Line)
        {
            context.DrawText(text, new(left + (Line - text.Width) / 2, beside.Center.Y - text.Height / 2));
            return;
        }

        var foot = Math.Clamp(beside.Center.Y + text.Width / 2, room.Top + text.Width, Math.Max(room.Top + text.Width, room.Bottom));
        using (context.PushTransform(Matrix.CreateRotation(-Math.PI / 2) * Matrix.CreateTranslation(left, foot)))
            context.DrawText(text, default);
    }

    /// <summary>The scale that says which colour is which number, on the right.</summary>
    protected void DrawScale(Rect area, ImmutableArray<uint> colours, double first, double last, ImmutableArray<GraphMark> marks)
    {
        const int stops = 32;
        var bar = new Rect(area.Right + BarGap, area.Top, BarWidth, area.Height);
        var brush = new LinearGradientBrush
        {
            StartPoint = new(0, 1, RelativeUnit.Relative),
            EndPoint = new(0, 0, RelativeUnit.Relative),
        };
        for (var i = 0; i <= stops; i++)
            brush.GradientStops.Add(new(Color.FromUInt32(GraphColours.At(colours, i / (double)stops)), i / (double)stops));
        context.DrawRectangle(brush, null, bar, 3, 3);

        var widest = 0.0;
        foreach (var mark in marks)
        {
            var (y, text) = (bar.Bottom - (mark.At - first) / (last - first) * bar.Height, ink.Number(mark.Text));
            context.DrawText(text, new(bar.Right + Gap, y - text.Height / 2));
            widest = Math.Max(widest, text.Width);
        }

        if (names.Third.Length > 0)
            DrawUpwards(names.Third, bar.Right + Gap + widest + Gap / 2, area);
    }

    protected void DrawLines(ImmutableArray<ImmutableArray<GraphPoint>> lines, Pen pen, Func<GraphPoint, Point> place)
    {
        foreach (var line in lines)
            context.DrawGeometry(null, pen, new PolylineGeometry(line.Select(place), isFilled: false));
    }

    /// <summary>The two short lines at the point of an arrow.</summary>
    protected void DrawHead(Pen pen, Point tip, double angle, double length)
    {
        foreach (var side in new[] { angle - 0.5, angle + 0.5 })
            context.DrawLine(pen, tip, new(tip.X - length * Math.Cos(side), tip.Y - length * Math.Sin(side)));
    }

    protected void DrawPixels(WriteableBitmap bitmap, Rect area) =>
        // With its size in dots too: Avalonia takes these for lengths otherwise, and shows a part.
        context.DrawImage(bitmap, new Rect(bitmap.PixelSize.ToSize(1)), area);
}
