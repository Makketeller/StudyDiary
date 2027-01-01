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
/// click, and that moves only on memory lane (<see cref="MemoryLane"/>) and at the
/// end of a review (<see cref="PuffDancer"/>). It keeps its colours in every theme,
/// like the logo. Every pose is the same body with other wings, eyes and things
/// to hold, and an outfit lies over it in every pose.
/// </summary>
public sealed class Puff : Control
{
    public static readonly StyledProperty<PuffPose> PoseProperty =
        AvaloniaProperty.Register<Puff, PuffPose>(nameof(Pose));

    /// <summary>How it holds itself on its way somewhere, or null while it stands in its pose.</summary>
    public static readonly StyledProperty<PuffStride?> StrideProperty =
        AvaloniaProperty.Register<Puff, PuffStride?>(nameof(Stride));

    /// <summary>What it wears. Look.axaml gives every Puff the same.</summary>
    public static readonly StyledProperty<Outfit> OutfitProperty =
        AvaloniaProperty.Register<Puff, Outfit>(nameof(Outfit), Outfit.None);

    /// <summary>Where it is in a dance, or null while it stands in its pose.</summary>
    public static readonly StyledProperty<DanceMoment?> DanceProperty =
        AvaloniaProperty.Register<Puff, DanceMoment?>(nameof(Dance));

    // What it is drawn on: the tuft begins just under the top, and the feet
    // stand on the bottom. Everything below is in these measures. A tall hat
    // reaches over the top, and a jump does too: nothing here is cut.
    private static readonly Rect Paper = new(0, 12, 240, 200);

    private static readonly IImmutableSolidColorBrush Body = Colour("#6FB7F2");
    private static readonly IImmutableSolidColorBrush Feathers = Colour("#4A93D3");
    private static readonly IImmutableSolidColorBrush Belly = Colour("#D5ECFF");
    private static readonly IImmutableSolidColorBrush Eyes = Colour("#232B3A");
    private static readonly IImmutableSolidColorBrush Beak = Colour("#F6A63C");
    private static readonly IImmutableSolidColorBrush UnderTheBeak = Colour("#E8912A");
    private static readonly IImmutableSolidColorBrush Mouth = Colour("#B5562F");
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

    private static readonly Geometry UpperBeak = Geometry.Parse("M106,120 Q120,108 134,120 Q120,127 106,120 Z");
    private static readonly Geometry LowerBeak = Geometry.Parse("M109,121 Q120,127 131,121 Q120,139 109,121 Z");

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
        AffectsRender<Puff>(PoseProperty, StrideProperty, OutfitProperty, DanceProperty);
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

    public Outfit Outfit
    {
        get => GetValue(OutfitProperty);
        set => SetValue(OutfitProperty, value);
    }

    public DanceMoment? Dance
    {
        get => GetValue(DanceProperty);
        set => SetValue(DanceProperty, value);
    }

    private OutfitDrawing Clothes => OutfitDrawing.Of(Outfit);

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

        if (Dance is { } dance)
        {
            DrawDancing(context, dance);
            return;
        }

        switch (Pose)
        {
            case PuffPose.Writing:
                DrawBird(context, right: Up);
                DrawPencil(context);
                break;

            case PuffPose.Reading:
                DrawBird(context, holdsGlass: true);
                DrawGlasses(context);
                break;

            case PuffPose.Searching:
                DrawBird(context, holdsGlass: true);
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

    private void DrawOnItsWay(DrawingContext context, PuffStride stride)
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

    private void DrawDancing(DrawingContext context, DanceMoment dance)
    {
        using var place = context.PushTransform(Matrix.CreateTranslation(dance.Aside, 0));

        // A thrown hat is not Puff's while it is in the air.
        var isHatOff = Clothes.IsThrown && dance.HatAbove > 0;
        var upsideDown = About(
            MiddleOfTheBody + new Vector(dance.Hip, -dance.Above), Matrix.CreateRotation(Matrix.ToRadians(dance.Somersault)));
        using (context.PushTransform(upsideDown))
        {
            DrawLegTo(context, -20, dance, dance.LeftFoot);
            DrawLegTo(context, 20, dance, dance.RightFoot);
            using (context.PushTransform(
                About(Ground, Matrix.CreateScale(1 + 0.1 * dance.Crouch, 1 - 0.17 * dance.Crouch)
                    * Matrix.CreateRotation(Matrix.ToRadians(dance.Lean)))
                * Matrix.CreateTranslation(dance.Hip, -dance.Above)))
                DrawBird(
                    context, left: WingAt(dance.LeftWing), right: WingAt(dance.RightWing), look: dance.Wink > 0.5 ? Look.Winking : Look.Happy,
                    aside: 20 * dance.Facing, turn: dance.Facing, stands: false, isHatOff: isHatOff, dance: dance);
        }

        if (!isHatOff)
            return;

        using (context.PushTransform(
            About(MiddleOfAHat, Matrix.CreateRotation(Matrix.ToRadians(dance.HatTurn)))
            * Matrix.CreateTranslation(0, -dance.HatAbove)))
            Clothes.Draw(context, OutfitLayer.Hat);
    }

    // The feet stay where they are while the body moves over them.
    private static void DrawLegTo(DrawingContext context, double side, DanceMoment dance, DanceFoot at)
    {
        var hip = new Point(120 + side + dance.Hip, 192 - dance.Above);
        var foot = new Point(120 + side + at.Aside, 208 - at.Above);
        context.DrawLine(Legs, hip, foot);
        using var _ = context.PushTransform(About(foot, Matrix.CreateRotation(Matrix.ToRadians(at.Turn))));
        context.DrawLine(Legs, foot + new Vector(-10, 1), foot + new Vector(10, 1));
    }

    private static readonly Point Ground = new(120, 208);
    private static readonly Point MiddleOfTheBody = new(120, 124);
    private static readonly Point TopOfTheHead = new(120, 60);
    private static readonly Point MiddleOfAHat = new(120, 50);

    private static Matrix About(Point middle, Matrix change) =>
        Matrix.CreateTranslation(-middle.X, -middle.Y) * change * Matrix.CreateTranslation(middle.X, middle.Y);

    // The spread wing, turned about the shoulder. Raised, it is further out, or
    // the body would hide it.
    private static Geometry WingAt(double raised)
    {
        var up = Math.Clamp(raised / 55, 0, 1);
        var wing = Spread.Clone();
        wing.Transform = new MatrixTransform(
            About(new Point(64, 126), Matrix.CreateScale(1 + 0.12 * up, 1 + 0.06 * up) * Matrix.CreateRotation(Matrix.ToRadians(raised)))
            * Matrix.CreateTranslation(-13 * up, -20 * up));
        return wing;
    }

    private enum Look
    {
        Awake,
        Happy,
        Winking,
        Asleep,
    }

    /// <param name="aside">How far to the right it looks.</param>
    /// <param name="above">How far over its place it is.</param>
    /// <param name="turn">How far its body is turned, from -1 for left to 1 for right.</param>
    /// <param name="holdsGlass">Whether it has glasses or a magnifying glass, which leaves no room for others.</param>
    /// <param name="isHatOff">Whether the hat is drawn somewhere else.</param>
    /// <param name="dance">What the head does in a dance.</param>
    private void DrawBird(
        DrawingContext context, Geometry? left = null, Geometry? right = null,
        Look look = Look.Awake, double aside = 0, double above = 0, bool stands = true, double turn = 0,
        bool holdsGlass = false, bool isHatOff = false, DanceMoment dance = default)
    {
        var clothes = Clothes;
        if (stands)
            context.DrawGeometry(null, Legs, Standing);

        using var _ = context.PushTransform(Matrix.CreateTranslation(0, -above));
        clothes.Draw(context, OutfitLayer.Back);
        // From the side the wings reach less far out.
        using (context.PushTransform(
            About(MiddleOfTheBody, Matrix.CreateScale(0.6 + 0.4 * Math.Abs(Math.Cos(dance.Spin)), 1))
            * Matrix.CreateTranslation(7 * turn, 0)))
        {
            context.DrawGeometry(Feathers, null, left ?? Down);
            using (context.PushTransform(Matrix.CreateScale(-1, 1) * Matrix.CreateTranslation(Paper.Width, 0)))
                context.DrawGeometry(Feathers, null, right ?? Down);
        }

        // The head turns the other way from the belly, and a hat goes with it.
        var head = About(TopOfTheHead, Matrix.CreateRotation(Matrix.ToRadians(dance.HatLean)))
            * Matrix.CreateTranslation(-5 * turn, dance.HatSinks);
        var belly = Matrix.CreateTranslation(13 * turn, 0);
        if (!clothes.HidesTuft || isHatOff)
        {
            using (context.PushTransform(head))
                context.DrawGeometry(Feathers, null, Tuft);
        }

        context.DrawEllipse(Body, null, MiddleOfTheBody, 76, 76);
        if (dance.Spin != 0)
        {
            DrawFrontInASpin(context, clothes, look, dance.Spin);
        }
        else
        {
            context.DrawEllipse(Belly, null, new Point(120 + 13 * turn, 156), 46, 38);
            DrawOnTheBody(context, clothes, belly);
            using (context.PushTransform(Matrix.CreateTranslation(0, dance.Nod)))
            {
                DrawFace(context, look, aside, dance.Beak);
                using (context.PushTransform(belly * Matrix.CreateTranslation(0, -dance.Nod)))
                    clothes.Draw(context, OutfitLayer.Front);
                if (!holdsGlass)
                {
                    using (context.PushTransform(Matrix.CreateTranslation(aside, 0)))
                        clothes.Draw(context, OutfitLayer.Eyes);
                }
            }
        }

        if (!isHatOff)
        {
            using (context.PushTransform(clothes.FramesTheFace ? Matrix.CreateTranslation(10 * turn, 0) : head))
                clothes.Draw(context, OutfitLayer.Hat);
        }
    }

    private static readonly Geometry RoundBody = new EllipseGeometry(new Rect(44, 48, 152, 152));

    private static void DrawOnTheBody(DrawingContext context, OutfitDrawing clothes, Matrix place)
    {
        if (!clothes.Shapes.Contains(OutfitLayer.Body))
            return;

        using (context.PushGeometryClip(RoundBody))
        using (context.PushTransform(place))
            clothes.Draw(context, OutfitLayer.Body);
    }

    // Puff is a ball, so its front goes round to the side, narrower and narrower,
    // and then it is its back that shows.
    private static void DrawFrontInASpin(DrawingContext context, OutfitDrawing clothes, Look look, double spin)
    {
        var front = About(MiddleOfTheBody, Matrix.CreateScale(Math.Max(0, Math.Cos(spin)), 1))
            * Matrix.CreateTranslation(76 * Math.Sin(spin), 0);
        var isInSight = Math.Cos(spin) > 0.05;
        using var _ = context.PushGeometryClip(RoundBody);
        if (isInSight)
        {
            using (context.PushTransform(front))
                context.DrawEllipse(Belly, null, new Point(120, 156), 46, 38);
        }

        clothes.Draw(context, OutfitLayer.Body);
        if (!isInSight)
            return;

        using (context.PushTransform(front))
        {
            DrawFace(context, look, aside: 0, open: 0);
            clothes.Draw(context, OutfitLayer.Front);
            clothes.Draw(context, OutfitLayer.Eyes);
        }
    }

    private static void DrawFace(DrawingContext context, Look look, double aside, double open)
    {
        foreach (var x in (double[])[92, 148])
            DrawEye(context, new Point(x + aside, 112), look != Look.Winking ? look : x < 120 ? Look.Awake : Look.Happy);
        using (context.PushTransform(Matrix.CreateTranslation(aside * 1.4, 0)))
            DrawBeak(context, open);
        foreach (var x in (double[])[72, 168])
            context.DrawEllipse(Cheeks, null, new Point(x + aside / 2, 132), 11, 7);
    }

    /// <param name="open">From 0 for shut to 1.</param>
    private static void DrawBeak(DrawingContext context, double open)
    {
        if (open < 0.05)
        {
            context.DrawGeometry(Beak, null, BeakShape);
            return;
        }

        context.DrawEllipse(Mouth, null, new Point(120, 121), 9, 2 + 7 * open);
        using (context.PushTransform(Matrix.CreateTranslation(0, 7 * open)))
            context.DrawGeometry(UnderTheBeak, null, LowerBeak);
        using (context.PushTransform(Matrix.CreateTranslation(0, -4 * open)))
            context.DrawGeometry(Beak, null, UpperBeak);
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
