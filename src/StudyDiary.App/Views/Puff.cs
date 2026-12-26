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
/// Puff, the bird of Inse (DESIGN §10): a drawing that is not in the way of a
/// click, and that moves only on memory lane (<see cref="MemoryLane"/>). It keeps
/// its colours in every theme, like the logo. Every pose is the same body with
/// other wings, eyes and things to hold.
/// </summary>
public sealed class Puff : Control
{
    public static readonly StyledProperty<PuffPose> PoseProperty =
        AvaloniaProperty.Register<Puff, PuffPose>(nameof(Pose));

    /// <summary>How it holds itself on its way somewhere, or null while it stands in its pose.</summary>
    public static readonly StyledProperty<PuffStride?> StrideProperty =
        AvaloniaProperty.Register<Puff, PuffStride?>(nameof(Stride));

    // What it is drawn on: the tuft begins just under the top, and the feet
    // stand on the bottom. Everything below is in these measures.
    private static readonly Rect Paper = new(0, 12, 240, 200);

    private static readonly IImmutableSolidColorBrush Body = Colour("#6FB7F2");
    private static readonly IImmutableSolidColorBrush Feathers = Colour("#4A93D3");
    private static readonly IImmutableSolidColorBrush Belly = Colour("#D5ECFF");
    private static readonly IImmutableSolidColorBrush Eyes = Colour("#232B3A");
    private static readonly IImmutableSolidColorBrush Beak = Colour("#F6A63C");
    private static readonly IImmutableSolidColorBrush Cheeks = Colour("#B3FF9C94");
    private static readonly IImmutableSolidColorBrush Yellow = Colour("#FFC94D");
    private static readonly IImmutableSolidColorBrush Glass = Colour("#EAF7FF");
    private static readonly IImmutableSolidColorBrush Sheets = Colour("#F7F1E3");

    private static readonly ImmutablePen Legs = Line("#E98A2B", 7);
    private static readonly ImmutablePen Lids = Line("#232B3A", 5);
    private static readonly ImmutablePen Handle = Line("#C9773F", 10);
    private static readonly ImmutablePen Rim = Line("#FFC94D", 7);
    private static readonly ImmutablePen SheetEdge = Line("#D8CDB4", 2);

    private static readonly Geometry Tuft = Geometry.Parse(
        "F1 M120,52 C112,40 100,34 92,36 C96,46 102,52 110,58 Z "
        + "M120,52 C118,36 122,24 130,18 C138,28 136,42 128,56 Z "
        + "M124,54 C132,42 144,38 152,42 C148,52 140,58 130,60 Z");

    private static readonly Geometry BeakShape =
        Geometry.Parse("M107,120 Q120,111 133,120 Q120,139 107,120 Z");

    private static readonly Geometry Standing = Geometry.Parse(
        "M100,184 V208 M90,209 H110 M140,184 V208 M130,209 H150");

    private static readonly Geometry InTheAir = Geometry.Parse(
        "M100,188 L94,204 M84,202 L104,208 M140,188 L146,204 M136,208 L156,202");

    // The left wing. The right one is its mirror image.
    private static readonly Geometry Down =
        Geometry.Parse("M48,112 C26,126 22,152 34,166 C50,162 62,148 62,130 Z");
    private static readonly Geometry Up =
        Geometry.Parse("M50,128 C22,112 14,86 20,70 C40,78 60,96 66,116 Z");
    private static readonly Geometry Spread = Geometry.Parse(
        "M58,140 C30,142 4,122 0,96 C6,96 12,98 16,100 C14,92 14,86 16,80 C40,84 62,100 70,118 Z");
    private static readonly Geometry AroundTheHandle =
        Geometry.Parse("M206,134 C214,152 206,170 190,172 C182,164 184,146 192,136 Z");

    static Puff()
    {
        AffectsRender<Puff>(PoseProperty, StrideProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<Puff>(false);
    }

    public PuffPose Pose
    {
        get => GetValue(PoseProperty);
        set => SetValue(PoseProperty, value);
    }

    public PuffStride? Stride
    {
        get => GetValue(StrideProperty);
        set => SetValue(StrideProperty, value);
    }

    /// <summary>How high it is when it is this wide.</summary>
    internal static double HeightAt(double width) => width * Paper.Height / Paper.Width;

    // As high as its width asks for.
    protected override Size MeasureOverride(Size availableSize) =>
        double.IsFinite(availableSize.Width)
            ? new Size(availableSize.Width, HeightAt(availableSize.Width))
            : Paper.Size;

    public override void Render(DrawingContext context)
    {
        var scale = Bounds.Width / Paper.Width;
        using var _ = context.PushTransform(
            Matrix.CreateTranslation(-Paper.X, -Paper.Y) * Matrix.CreateScale(scale, scale));

        if (Stride is { } stride)
        {
            DrawOnItsWay(context, stride);
            return;
        }

        switch (Pose)
        {
            case PuffPose.Writing:
                DrawBird(context, right: Up);
                DrawPencil(context);
                break;

            case PuffPose.Reading:
                DrawBird(context);
                DrawGlasses(context);
                break;

            case PuffPose.Searching:
                DrawBird(context);
                DrawMagnifyingGlass(context);
                context.DrawGeometry(Feathers, null, AroundTheHandle);
                break;

            case PuffPose.LookingBack:
                DrawBird(context, aside: -17);
                break;

            case PuffPose.Practising:
                DrawBird(context, left: Up, right: Up);
                break;

            case PuffPose.TakingOff:
                context.DrawGeometry(null, Legs, InTheAir);
                DrawBird(context, left: Spread, right: Spread, look: Look.Happy, above: 4, stands: false);
                break;

            case PuffPose.Asleep:
                using (context.PushTransform(
                    Matrix.CreateScale(0.8, 0.8) * Matrix.CreateTranslation(24, -2)))
                    DrawBird(context, look: Look.Asleep, stands: false);
                DrawBook(context, new Rect(38, 152, 164, 29), "#FF9A86", "#E8735F");
                DrawBook(context, new Rect(28, 181, 172, 30), "#A995F0", "#8069D6");
                break;

            default:
                DrawBird(context);
                break;
        }
    }

    private static void DrawOnItsWay(DrawingContext context, PuffStride stride)
    {
        DrawLeg(context, 100, stride, stride.Step);
        DrawLeg(context, 140, stride, stride.Step + Math.PI);

        // It sways over its feet, and leans the way it flies.
        var lean = 4 * stride.Walking * Math.Sin(stride.Step) + 8 * stride.Flying * stride.Turn;
        var above = 5 * stride.Walking * Math.Abs(Math.Sin(stride.Step));
        var spread = stride.Flying > 0.35 ? WingsAt(stride.Beat) : null;
        using var _ = context.PushTransform(
            Matrix.CreateTranslation(-120, -190) * Matrix.CreateRotation(Matrix.ToRadians(lean))
            * Matrix.CreateTranslation(120, 190 - above));
        DrawBird(
            context, left: spread, right: spread, look: spread is null ? Look.Awake : Look.Happy,
            aside: 20 * stride.Turn, turn: stride.Turn, stands: false);
    }

    private static void DrawLeg(DrawingContext context, double x, PuffStride stride, double step)
    {
        var forward = 13 * stride.Walking * Math.Sin(step) * (stride.Turn < 0 ? -1 : 1);
        var up = 11 * stride.Walking * Math.Max(0, Math.Cos(step)) + 10 * stride.Flying;
        var foot = new Point(x + forward, 208 - up);
        var toes = foot + new Vector(7 * stride.Turn, 1);
        context.DrawLine(Legs, foot - new Vector(0, 28), foot);
        context.DrawLine(Legs, toes - new Vector(10, 0), toes + new Vector(10, 0));
    }

    // The spread wing, lower and higher about the shoulder.
    private static Geometry WingsAt(double beat)
    {
        var wing = Spread.Clone();
        wing.Transform = new MatrixTransform(
            Matrix.CreateTranslation(0, -118) * Matrix.CreateScale(1, 0.35 + 0.65 * Math.Cos(beat)) * Matrix.CreateTranslation(0, 118));
        return wing;
    }

    private enum Look
    {
        Awake,
        Happy,
        Asleep,
    }

    /// <param name="aside">How far to the right it looks.</param>
    /// <param name="above">How far over its place it is.</param>
    /// <param name="turn">How far its body is turned, from -1 for left to 1 for right.</param>
    private static void DrawBird(
        DrawingContext context, Geometry? left = null, Geometry? right = null,
        Look look = Look.Awake, double aside = 0, double above = 0, bool stands = true, double turn = 0)
    {
        if (stands)
            context.DrawGeometry(null, Legs, Standing);

        using var _ = context.PushTransform(Matrix.CreateTranslation(0, -above));
        using (context.PushTransform(Matrix.CreateTranslation(7 * turn, 0)))
        {
            context.DrawGeometry(Feathers, null, left ?? Down);
            using (context.PushTransform(Matrix.CreateScale(-1, 1) * Matrix.CreateTranslation(Paper.Width, 0)))
                context.DrawGeometry(Feathers, null, right ?? Down);
        }

        using (context.PushTransform(Matrix.CreateTranslation(-5 * turn, 0)))
            context.DrawGeometry(Feathers, null, Tuft);
        context.DrawEllipse(Body, null, new Point(120, 124), 76, 76);
        context.DrawEllipse(Belly, null, new Point(120 + 13 * turn, 156), 46, 38);

        foreach (var x in (double[])[92, 148])
            DrawEye(context, new Point(x + aside, 112), look);
        using (context.PushTransform(Matrix.CreateTranslation(aside * 1.4, 0)))
            context.DrawGeometry(Beak, null, BeakShape);
        foreach (var x in (double[])[72, 168])
            context.DrawEllipse(Cheeks, null, new Point(x + aside / 2, 132), 11, 7);
    }

    private static void DrawEye(DrawingContext context, Point at, Look look)
    {
        if (look == Look.Awake)
        {
            context.DrawEllipse(Eyes, null, at, 10, 10);
            context.DrawEllipse(Brushes.White, null, at + new Vector(3.5, -4), 3.6, 3.6);
            return;
        }

        // A bow upwards for joy, and downwards for sleep.
        var bow = look == Look.Happy
            ? (Ends: at + new Vector(0, 3), Middle: at + new Vector(0, -9))
            : (Ends: at + new Vector(0, -2), Middle: at + new Vector(0, 9));
        var lid = new StreamGeometry();
        using (var draw = lid.Open())
        {
            draw.BeginFigure(bow.Ends - new Vector(10, 0), isFilled: false);
            draw.QuadraticBezierTo(bow.Middle, bow.Ends + new Vector(10, 0));
            draw.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, Lids, lid);
    }

    private static readonly Geometry PencilTip = Geometry.Parse("M26,-6 L44,0 L26,6 Z");
    private static readonly Geometry PencilLead = Geometry.Parse("M38,-2 L44,0 L38,2 Z");

    private static void DrawPencil(DrawingContext context)
    {
        using var _ = context.PushTransform(
            Matrix.CreateRotation(Matrix.ToRadians(-76)) * Matrix.CreateTranslation(207, 112));
        context.FillRectangle(Yellow, new Rect(-34, -6, 60, 12));
        context.FillRectangle(Colour("#E3A52F"), new Rect(-34, -2, 60, 4));
        context.FillRectangle(Colour("#F08A80"), new Rect(-46, -6, 13, 12), 3);
        context.DrawGeometry(Colour("#F7E3C4"), null, PencilTip);
        context.DrawGeometry(Eyes, null, PencilLead);
    }

    private static readonly Geometry Bridge = Geometry.Parse("M113,108 Q120,102 127,108");

    private static void DrawGlasses(DrawingContext context)
    {
        foreach (var x in (double[])[92, 148])
            context.DrawEllipse(Colour("#1AFFFFFF"), Lids, new Point(x, 112), 21, 21);
        context.DrawGeometry(null, Lids, Bridge);
    }

    private static void DrawMagnifyingGlass(DrawingContext context)
    {
        context.DrawLine(Handle, new Point(172, 136), new Point(196, 160));
        context.DrawEllipse(Glass, Rim, new Point(152, 114), 29, 29);
        context.DrawEllipse(Eyes, null, new Point(152, 114), 15, 15);
        context.DrawEllipse(Brushes.White, null, new Point(157, 108), 5.5, 5.5);
    }

    // Lying down, with its back to the left.
    private static void DrawBook(DrawingContext context, Rect place, string cover, string back)
    {
        context.FillRectangle(Colour(cover), place, 6);
        context.FillRectangle(Sheets, new Rect(
            new Point(place.X + 12, place.Y + 6), new Point(place.Right, place.Bottom - 6)));
        context.DrawLine(SheetEdge,
            new Point(place.X + 16, place.Center.Y), new Point(place.Right - 1, place.Center.Y));
        context.DrawRectangle(Colour(back), null, new RoundedRect(
            new Rect(place.X, place.Y, 13, place.Height), 6, 0, 0, 6));
    }

    private static ImmutableSolidColorBrush Colour(string colour) => new(Color.Parse(colour));

    private static ImmutablePen Line(string colour, double thickness) =>
        new(Colour(colour), thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
}
