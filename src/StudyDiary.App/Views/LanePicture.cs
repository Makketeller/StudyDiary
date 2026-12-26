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
/// The hills and the lane itself, seen from one place along it. They have no
/// end: whatever is in sight is worked out from there. The further away a hill
/// is, the less it moves.
/// </summary>
public sealed class LanePicture : Control
{
    public static readonly StyledProperty<double> CameraProperty =
        AvaloniaProperty.Register<LanePicture, double>(nameof(Camera));

    public static readonly StyledProperty<SkyColours?> ColoursProperty =
        AvaloniaProperty.Register<LanePicture, SkyColours?>(nameof(Colours));

    public static readonly StyledProperty<double> ScaleProperty =
        AvaloniaProperty.Register<LanePicture, double>(nameof(Scale), 1);

    public static readonly StyledProperty<double> LiftProperty =
        AvaloniaProperty.Register<LanePicture, double>(nameof(Lift));

    /// <summary>How far over the bottom of the page the picture of the lane begins.</summary>
    internal const double LaneHeight = 240;

    private const double LaneWidth = 44;

    // Close enough together to look like a curve.
    private const double BetweenPoints = 12;

    // A wave each: how high over the bottom, how much up and down, how long,
    // where it begins, and how much of the camera's way it follows.
    private sealed record Hill(double Height, double Swing, double Length, double Start, double Follows)
    {
        public double DepthAt(double x, double camera) => -Height - Swing * Math.Sin((x + camera * Follows) / Length + Start);
    }

    private static readonly Hill Far = new(230, 30, 150, -2.9, 0.05);
    private static readonly Hill Middle = new(204, 22, 110, -2.3, 0.1);
    private static readonly Hill Near = new(172, 12, 210, -1.3, 0.2);

    static LanePicture()
    {
        AffectsRender<LanePicture>(CameraProperty, ColoursProperty, ScaleProperty, LiftProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<LanePicture>(false);
    }

    /// <summary>The place along the lane that is in the middle.</summary>
    public double Camera
    {
        get => GetValue(CameraProperty);
        set => SetValue(CameraProperty, value);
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

    /// <summary>How much higher everything is than at the bottom of the page.</summary>
    public double Lift
    {
        get => GetValue(LiftProperty);
        set => SetValue(LiftProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Colours is not { } colours || Bounds.Width == 0)
            return;

        // From here on (0, 0) is the middle of the lane's bottom edge, and lengths are the lane's own.
        using var _ = context.PushTransform(
            Matrix.CreateScale(Scale, Scale) * Matrix.CreateTranslation(Bounds.Width / 2, Bounds.Height - Lift));
        var half = Bounds.Width / 2 / Scale;

        foreach (var (hill, colour) in new[] { (Far, colours.FarHill), (Middle, colours.MiddleHill), (Near, colours.NearHill) })
            context.DrawGeometry(Fill(colour), null, Curve(half, x => hill.DepthAt(x, Camera), bottom: Lift / Scale));

        context.DrawGeometry(
            null, new ImmutablePen(Fill(colours.Path), LaneWidth),
            Curve(half + LaneWidth, x => Lane.DepthAt(x + Camera) - LaneHeight, bottom: null));
    }

    /// <param name="bottom">Down to where it is filled, or null for only a line.</param>
    private static StreamGeometry Curve(double half, Func<double, double> depthAt, double? bottom)
    {
        var curve = new StreamGeometry();
        using var draw = curve.Open();
        draw.BeginFigure(new Point(-half, bottom ?? depthAt(-half)), isFilled: bottom is not null);
        for (var x = -half; x < half + BetweenPoints; x += BetweenPoints)
            draw.LineTo(new Point(x, depthAt(x)));
        if (bottom is { } depth)
            draw.LineTo(new Point(half + BetweenPoints, depth));
        draw.EndFigure(isClosed: bottom is not null);
        return curve;
    }

    private static ImmutableSolidColorBrush Fill(string colour) => new(Color.Parse(colour));
}
