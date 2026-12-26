// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The sky over memory lane, with the sun or the moon beside the card. Where
/// they are and in what colours comes from <see cref="SkyMoment"/> and
/// <see cref="SkyColours"/>; this only draws.
/// </summary>
public sealed class SkyPicture : Control
{
    public static readonly StyledProperty<SkyMoment> MomentProperty =
        AvaloniaProperty.Register<SkyPicture, SkyMoment>(nameof(Moment));

    public static readonly StyledProperty<SkyColours?> ColoursProperty =
        AvaloniaProperty.Register<SkyPicture, SkyColours?>(nameof(Colours));

    public static readonly StyledProperty<double> ScaleProperty =
        AvaloniaProperty.Register<SkyPicture, double>(nameof(Scale), 1);

    public static readonly StyledProperty<double> SideProperty =
        AvaloniaProperty.Register<SkyPicture, double>(nameof(Side));

    // Stars and clouds are placed on a sheet of this size, stretched over the page.
    private static readonly Size Sheet = new(984, 760);

    // Where the sun is when it is highest: on the right it is under a button.
    private const double HighOnTheLeft = 88;
    private const double HighOnTheRight = 172;

    // And when it has just set, all of it behind the hills.
    private const double Low = 592;

    private const double FurthestFromTheEdge = 130;
    private const double RadiusOfTheMoon = 46;

    private static readonly (double X, double Y, double Size)[] Stars =
    [
        (150, 40, 1.1), (200, 92, 0.7), (24, 212, 1), (88, 268, 0.7), (44, 352, 0.9), (98, 424, 0.6), (262, 30, 0.6),
        (716, 26, 0.7), (740, 84, 1), (890, 140, 0.8), (944, 214, 1.1), (900, 300, 0.6), (950, 372, 0.8), (886, 430, 1),
    ];

    private static readonly (double X, double Y, double Size)[] Clouds = [(896, 176, 0.9), (24, 262, 0.7), (736, 62, 0.5)];

    private static readonly Geometry Star =
        Geometry.Parse("M0,-6 Q0.9,-0.9 6,0 Q0.9,0.9 0,6 Q-0.9,0.9 -6,0 Q-0.9,-0.9 0,-6 Z");

    private static readonly Geometry SunFace =
        Geometry.Parse("M-17,-5 Q-12,-11 -7,-5 M7,-5 Q12,-11 17,-5 M-6,6 Q0,12 6,6");

    private static readonly Geometry Crescent =
        Geometry.Parse("M12,-36 A38,38 0 1 0 36,14 A31,31 0 0 1 12,-36 Z");

    private static readonly Geometry MoonFace =
        Geometry.Parse("M-22,0 Q-17,5 -12,0 M-15,15 Q-10,19 -5,15");

    private static readonly IImmutableSolidColorBrush Cheeks = new ImmutableSolidColorBrush(Color.Parse("#F2785C"), 0.5);

    static SkyPicture()
    {
        AffectsRender<SkyPicture>(MomentProperty, ColoursProperty, ScaleProperty, SideProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<SkyPicture>(false);
    }

    public SkyMoment Moment
    {
        get => GetValue(MomentProperty);
        set => SetValue(MomentProperty, value);
    }

    public SkyColours? Colours
    {
        get => GetValue(ColoursProperty);
        set => SetValue(ColoursProperty, value);
    }

    public double Scale
    {
        get => GetValue(ScaleProperty);
        set => SetValue(ScaleProperty, value);
    }

    /// <summary>How wide it is free of the card, on each side.</summary>
    public double Side
    {
        get => GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Colours is not { } colours || Bounds.Height == 0)
            return;

        var (across, down) = (Bounds.Width / Sheet.Width, Bounds.Height / Sheet.Height);
        context.FillRectangle(SkyOf(colours), new Rect(Bounds.Size));

        var light = PlaceOfTheLight(down);
        if (Moment.Night > 0)
        {
            using var _ = context.PushOpacity(Moment.Night);
            foreach (var (x, y, size) in Stars)
            {
                // The dark part of the moon is there too, so no star shines through it.
                var place = new Point(x * across, y * down);
                if (Point.Distance(place, light) > RadiusOfTheMoon * Scale)
                    DrawAt(context, place, size * Scale, () => context.DrawGeometry(Fill(colours.Star), null, Star));
            }
        }

        if (Moment.Day > 0)
        {
            using var _ = context.PushOpacity(Moment.Day);
            foreach (var (x, y, size) in Clouds)
                DrawAt(context, new Point(x * across, y * down), size * Scale, () => DrawCloud(context, Fill(colours.Cloud)));
        }

        using (context.PushOpacity(Moment.Clearness))
            DrawAt(context, light, Scale, () => DrawLight(context, colours));
    }

    private Point PlaceOfTheLight(double down)
    {
        var fromTheEdge = Math.Min(Side / 2, FurthestFromTheEdge);
        var high = (Moment.IsOnTheRight ? HighOnTheRight : HighOnTheLeft) * Math.Max(down, 1);
        return new(
            Moment.IsOnTheRight ? Bounds.Width - fromTheEdge : fromTheEdge,
            Low * down + (high - Low * down) * Moment.Height);
    }

    private static void DrawAt(DrawingContext context, Point place, double scale, Action draw)
    {
        using var _ = context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(place.X, place.Y));
        draw();
    }

    // One colour behind the heading, and from there over into the other.
    private static ImmutableLinearGradientBrush SkyOf(SkyColours colours) => new(
        [new(0.12, Color.Parse(colours.Top)), new(0.71, Color.Parse(colours.Bottom))],
        startPoint: new RelativePoint(0, 0, RelativeUnit.Relative), endPoint: new RelativePoint(0, 1, RelativeUnit.Relative));

    private static void DrawCloud(DrawingContext context, IBrush brush)
    {
        context.DrawEllipse(brush, null, new Point(0, 0), 16, 16);
        context.DrawEllipse(brush, null, new Point(20, -9), 20, 20);
        context.DrawEllipse(brush, null, new Point(44, -2), 15, 15);
        context.FillRectangle(brush, new Rect(-16, -2, 75, 18), 9);
    }

    private void DrawLight(DrawingContext context, SkyColours colours)
    {
        var (light, face) = (Fill(colours.Light), Line(colours.Face, 2.6));
        if (Moment.IsMoonUp)
        {
            DrawGlow(context, colours.Glow, 92, 0.6);
            context.DrawGeometry(light, null, Crescent);
            context.DrawGeometry(null, face, MoonFace);
            context.DrawEllipse(Cheeks, null, new Point(-24, 9), 4.5, 3);
            return;
        }

        DrawGlow(context, colours.Glow, 96, 0.85);
        var ray = Line(colours.Light, 5);
        for (var i = 0; i < 12; i++)
        {
            var way = new Vector(Math.Sin(i * Math.PI / 6), -Math.Cos(i * Math.PI / 6));
            context.DrawLine(ray, default(Point) + way * 46, default(Point) + way * (i % 2 == 0 ? 58 : 54));
        }

        context.DrawEllipse(light, null, default, 36, 36);
        context.DrawEllipse(new ImmutableSolidColorBrush(Color.Parse(colours.Glow), 0.45), null, new Point(-3, -4), 29, 29);
        context.DrawGeometry(null, face, SunFace);
        foreach (var x in (double[])[-21, 21])
            context.DrawEllipse(Cheeks, null, new Point(x, 4), 5, 3.2);
    }

    private static void DrawGlow(DrawingContext context, string colour, double radius, double opacity)
    {
        var glow = Color.Parse(colour);
        var brush = new ImmutableRadialGradientBrush([Stop(0.3, 0.75), Stop(0.62, 0.22), Stop(1, 0)], opacity, radiusX: null, radiusY: null);
        context.DrawEllipse(brush, null, default, radius, radius);

        ImmutableGradientStop Stop(double at, double strength) => new(at, new Color((byte)(255 * strength), glow.R, glow.G, glow.B));
    }

    private static ImmutableSolidColorBrush Fill(string colour) => new(Color.Parse(colour));

    private static ImmutablePen Line(string colour, double thickness) =>
        new(Fill(colour), thickness, lineCap: PenLineCap.Round);
}
