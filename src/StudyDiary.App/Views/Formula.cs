// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using RaTeX;
using RaTeX.Avalonia;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A formula, drawn in the colour of the text around it. Look.axaml says how
/// large.
/// </summary>
public sealed class Formula : Decorator
{
    private readonly DisplayList _layout;
    private readonly FormulaControl _drawing = new();

    private Formula(DisplayList layout)
    {
        _layout = layout;
        Child = _drawing;
        _drawing.RenderTransformOrigin = RelativePoint.TopLeft;
        Colour();
    }

    /// <summary>The formula, or null and the reason it cannot be drawn.</summary>
    public static Formula? TryDraw(string latex, bool isOnItsOwn, out string? problem)
    {
        var reading = FormulaReader.Read(latex, isOnItsOwn);
        problem = reading.Problem;
        if (reading.Layout is null)
            return null;

        try
        {
            // A letter from another font, such as "å", has a size only
            // Avalonia knows.
            var measured = FormulaLayout.MeasureFallbackGlyphs(reading.Layout);
            if (measured.Length > 0)
                reading = FormulaReader.Read(latex, isOnItsOwn, measured);
        }
        catch (RatexRenderException)
        {
            // Then it is drawn with the sizes it has.
        }

        var formula = new Formula(reading.Layout!);
        problem = formula._drawing.PreparationError?.Message;
        return problem is null ? formula : null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextElement.ForegroundProperty)
            Colour();
    }

    // A formula cannot be folded, so one within a line that is wider than the
    // page is drawn smaller. One of its own is in a box that scrolls. In the
    // diary's list a tall one is drawn smaller too (its MaxHeight).
    protected override Size MeasureOverride(Size availableSize)
    {
        _drawing.Measure(Size.Infinity);
        var full = _drawing.DesiredSize;
        var scale = Math.Min(1, Math.Min(
            full.Width > 0 ? availableSize.Width / full.Width : 1,
            full.Height > 0 ? availableSize.Height / full.Height : 1));

        _drawing.RenderTransform = scale < 1 ? new ScaleTransform(scale, scale) : null;
        // What a line of text asks a control for, to stand level with it.
        TextBlock.SetBaselineOffset(this, _drawing.Baseline * scale);
        return full * scale;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _drawing.Arrange(new Rect(_drawing.DesiredSize));
        return finalSize;
    }

    // The engine makes black what has no colour of its own.
    private void Colour()
    {
        var ink = TextElement.GetForeground(this) is ISolidColorBrush brush ? brush.Color : Colors.Black;
        var colour = new RatexColor(ink.R / 255f, ink.G / 255f, ink.B / 255f, ink.A / 255f);
        _drawing.DisplayList = _layout with
        {
            Items = [.. _layout.Items.Select(item => item.Color == RatexColor.Black ? item with { Color = colour } : item)],
        };
    }
}
