// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A molecule, drawn in the colour of the text around it, so that it is right
/// in every theme. It does not say its name, not even to a screen reader: the
/// name may be the answer.
/// </summary>
public sealed class MoleculePicture : Control
{
    /// <summary>How long a bond is, where there is room for it.</summary>
    private const double BondLength = 36;

    private readonly MoleculeDrawing _drawing;

    public MoleculePicture(Molecule molecule)
    {
        _drawing = new(molecule);
        AutomationProperties.SetName(this, "A drawn molecule");
    }

    /// <summary>The molecule, or null and the reason it cannot be drawn.</summary>
    public static MoleculePicture? TryDraw(string code, out string? problem)
    {
        var reading = MoleculeReader.Read(code);
        problem = reading.Problem;
        return reading.Molecule is null ? null : new(reading.Molecule);
    }

    // One that is wider than the page is drawn smaller, as a formula is.
    protected override Size MeasureOverride(Size availableSize)
    {
        var (width, height) = (_drawing.Right - _drawing.Left, _drawing.Bottom - _drawing.Top);
        var scale = Math.Min(BondLength, Math.Min(availableSize.Width / width, availableSize.Height / height));
        return new(width * scale, height * scale);
    }

    public override void Render(DrawingContext context)
    {
        // A page that is just opening can be drawn once before it has any room.
        var scale = Math.Min(BondLength, Bounds.Width / (_drawing.Right - _drawing.Left));
        if (scale <= 0)
            return;

        Draw(context, _drawing, TextElement.GetForeground(this), TextElement.GetFontFamily(this),
            new Point(-_drawing.Left * scale, -_drawing.Top * scale), scale);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextElement.ForegroundProperty || change.Property == TextElement.FontFamilyProperty)
            InvalidateVisual();
    }

    /// <param name="origin">Where the drawing's 0, 0 is.</param>
    /// <param name="scale">How long a bond is.</param>
    internal static void Draw(
        DrawingContext context, MoleculeDrawing drawing, IBrush? ink, FontFamily font, Point origin, double scale)
    {
        // As heavy as the strokes of the letters.
        var pen = new Pen(ink, Math.Max(1, scale / 22), lineCap: PenLineCap.Round);
        foreach (var line in drawing.Lines)
            context.DrawLine(pen, At(line.X1, line.Y1), At(line.X2, line.Y2));

        foreach (var wedge in drawing.Wedges)
        {
            var triangle = new PolylineGeometry(
                [At(wedge.X1, wedge.Y1), At(wedge.X2, wedge.Y2), At(wedge.X3, wedge.Y3)], isFilled: true);
            context.DrawGeometry(ink, null, triangle);
        }

        foreach (var letters in drawing.Letters)
        {
            var text = new FormattedText(
                letters.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(font), letters.Size * scale, ink);
            var middle = At(letters.X, letters.Y);
            // The middle of a capital, not of the line it stands in, which has
            // room for letters that go lower.
            var capital = letters.Size * scale * 0.73;
            context.DrawText(text, new Point(middle.X - text.Width / 2, middle.Y + capital / 2 - text.Baseline));
        }

        Point At(double x, double y) => new(origin.X + x * scale, origin.Y + y * scale);
    }
}
