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

/// <summary>Draws a field as a landscape in a box, with the numbers on the sides that are in front.</summary>
internal sealed class SurfacePainter(
    FieldPlot plot, double turn, double tilt, PixelPicture pixels, double scale,
    DrawingContext context, GraphInk ink, Rect room, GraphNames names, bool isBare)
    : GraphPainter(context, ink, room, names, isBare)
{
    // Kept for the next picture, which is drawn while the user drags. Only the
    // window's own thread draws.
    private static readonly SurfaceDrawing Drawing = new();

    private readonly SurfaceEye _eye = Eye(turn, tilt, room.Size, isBare);

    private static SurfaceEye Eye(double turn, double tilt, Size size, bool isBare, double times = 1) =>
        new(turn, tilt, size.Width * times, size.Height * times, (isBare ? 2 : 48) * times, (isBare ? 2 : 32) * times);

    public override Func<Point, Point?>? Paint()
    {
        if (Room.Width < 4 * Line || Room.Height < 4 * Line)
            return null;

        if (!IsBare)
            DrawBox();

        // On a screen with large dots the edge would look like a staircase, so
        // it is drawn twice as large and shrunk.
        var times = scale < 1.5 ? 2 * scale : scale;
        var size = new PixelSize((int)Math.Round(Room.Width * times), (int)Math.Round(Room.Height * times));
        var colours = Ink.Fields.For(plot);
        var bitmap = pixels.Show(size, (plot, colours, turn, tilt), (dots, width, height) =>
            Drawing.Draw(dots, width, height, plot, Eye(turn, tilt, Room.Size, IsBare, times), colours, lineWidth: IsBare ? 0 : times));
        using (Context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = Avalonia.Media.Imaging.BitmapInterpolationMode.MediumQuality }))
            DrawPixels(bitmap, Room);
        return null;
    }

    // The floor and the two walls behind the surface, before the surface.
    private void DrawBox()
    {
        var (grid, axis) = (new Pen(Ink.Grid), new Pen(Ink.Axis));
        var (wallX, wallY) = (_eye.BackWallX, _eye.BackWallY);
        const double floor = SurfaceEye.Floor, ceiling = SurfaceEye.Ceiling;
        var (xs, ys, zs) = (
            GraphMarks.Between(plot.Left, plot.Right, 5), GraphMarks.Between(plot.Bottom, plot.Top, 5),
            GraphMarks.Between(plot.Lowest, plot.Highest, 4));

        foreach (var x in xs.Select(mark => InBox(mark.At, plot.Left, plot.Right)))
        {
            Stroke(grid, (x, -1, floor), (x, 1, floor));
            Stroke(grid, (x, wallY, floor), (x, wallY, ceiling));
        }

        foreach (var y in ys.Select(mark => InBox(mark.At, plot.Bottom, plot.Top)))
        {
            Stroke(grid, (-1, y, floor), (1, y, floor));
            Stroke(grid, (wallX, y, floor), (wallX, y, ceiling));
        }

        foreach (var z in zs.Select(HeightOf))
        {
            Stroke(grid, (-1, wallY, z), (1, wallY, z));
            Stroke(grid, (wallX, -1, z), (wallX, 1, z));
        }

        foreach (var side in new[] { -1, 1 })
        {
            Stroke(axis, (-1, side, floor), (1, side, floor));
            Stroke(axis, (side, -1, floor), (side, 1, floor));
        }

        DrawAlong(xs.Select(mark => (InBox(mark.At, plot.Left, plot.Right), mark.Text)), Names.Across, "x",
            x => See((x, -wallY, floor)), outwards: See((0, -wallY, 0)) - See((0, 0, 0)), along: See((1, 0, 0)) - See((0, 0, 0)));
        DrawAlong(ys.Select(mark => (InBox(mark.At, plot.Bottom, plot.Top), mark.Text)), Names.Up, "y",
            y => See((-wallX, y, floor)), outwards: See((-wallX, 0, 0)) - See((0, 0, 0)), along: See((0, 1, 0)) - See((0, 0, 0)));

        // The heights go up at the corner that is farthest to the left.
        var corner = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }.MinBy(corner => See((corner.Item1, corner.Item2, 0)).X);
        Stroke(axis, (corner.Item1, corner.Item2, floor), (corner.Item1, corner.Item2, ceiling));
        var (foot, top) = (See((corner.Item1, corner.Item2, floor)), See((corner.Item1, corner.Item2, ceiling)));
        // From nearly above there is no height to be seen.
        if (foot.Y - top.Y < 3 * Line)
            return;

        foreach (var mark in zs)
        {
            var (at, text) = (See((corner.Item1, corner.Item2, HeightOf(mark))), Ink.Number(mark.Text));
            if (foot.Y - at.Y > 0.8 * Line)
                Context.DrawText(text, new(at.X - Gap - text.Width, at.Y - text.Height / 2));
        }

        var name = Ink.Words(Names.Third.Length > 0 ? Names.Third : "z", Ink.Text, Room.Width / 3);
        Context.DrawText(name, new(Math.Max(Room.Left, top.X - name.Width / 2), top.Y - 1.4 * Line));

        double HeightOf(GraphMark mark) => InBox(mark.At, plot.Lowest, plot.Highest) * ceiling;
    }

    // The numbers and the name of an axis on the floor, outside the box.
    private void DrawAlong(
        IEnumerable<(double At, string Text)> marks, string name, string usual, Func<double, Point> place, Point outwards, Point along)
    {
        // An axis that points at the eye is too short for them.
        if (Length(along) < 0.3 * Length(See((1, 0, 0)) - See((-1, 0, 0))) && Length(along) < 5 * Line)
            return;

        var away = outwards / Math.Max(Length(outwards), 1e-9);
        foreach (var (at, text) in marks)
            Write(Ink.Number(text), place(at), 0.95 * Line);
        Write(Ink.Words(name.Length > 0 ? name : usual, Ink.Text, Room.Width / 2), place(0), 2.2 * Line);

        void Write(FormattedText text, Point at, double distance)
        {
            // A wide text needs more room to the side than below.
            var middle = at + new Point(away.X * (distance * 0.7 + text.Width * 0.3), Math.Max(0.75, away.Y) * distance);
            Context.DrawText(text, new(
                Math.Clamp(middle.X - text.Width / 2, Room.Left, Math.Max(Room.Left, Room.Right - text.Width)), middle.Y - text.Height / 2));
        }

        static double Length(Point point) => Math.Sqrt(point.X * point.X + point.Y * point.Y);
    }

    private static double InBox(double at, double from, double to) => (at - from) / (to - from) * 2 - 1;

    private Point See((double X, double Y, double Z) place)
    {
        var (x, y, _) = _eye.See(place.X, place.Y, place.Z);
        return new(Room.X + x, Room.Y + y);
    }

    private void Stroke(Pen pen, (double, double, double) from, (double, double, double) to) => Context.DrawLine(pen, See(from), See(to));
}
