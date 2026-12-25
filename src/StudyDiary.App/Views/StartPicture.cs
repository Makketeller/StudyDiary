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
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>What a ready-made graph looks like, on its button, without axes or numbers.</summary>
public sealed class StartPicture : Control
{
    public static readonly StyledProperty<GraphKindFacts?> KindProperty =
        AvaloniaProperty.Register<StartPicture, GraphKindFacts?>(nameof(Kind));

    public static readonly StyledProperty<IBrush?> StrokeProperty = AvaloniaProperty.Register<StartPicture, IBrush?>(nameof(Stroke));

    public static readonly StyledProperty<IBrush?> GridProperty = GraphPicture.GridProperty.AddOwner<StartPicture>();

    public static readonly StyledProperty<IBrush?> CardProperty = GraphPicture.CardProperty.AddOwner<StartPicture>();

    private readonly PixelPicture _pixels = new();
    private GraphPlot? _plot;

    static StartPicture() => AffectsRender<StartPicture>(KindProperty, StrokeProperty, GridProperty, CardProperty);

    /// <summary>What to draw of the formula, which a map and a surface have in common.</summary>
    public GraphKindFacts? Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public IBrush? Grid
    {
        get => GetValue(GridProperty);
        set => SetValue(GridProperty, value);
    }

    public IBrush? Card
    {
        get => GetValue(CardProperty);
        set => SetValue(CardProperty, value);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Work();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty)
            Work();
    }

    private void Work()
    {
        _plot = DataContext is GraphStart start && Kind is { } kind
            ? GraphPlot.Of(start.Graph with { Kind = kind.Fresh.Kind, HasContours = false }, out _, isSmall: true)
            : null;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_plot is not { } plot || Bounds.Width <= 0)
            return;

        var ink = new GraphInk(
            [Stroke, Stroke, Stroke], Stroke, Grid, Grid,
            new GraphColours(GraphPicture.ColourOf(Stroke), GraphPicture.ColourOf(Card)), TextElement.GetFontFamily(this));
        GraphPainter.For(
            plot, context, ink, new(Bounds.Size), new("", "", ""), _pixels, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1, isBare: true).Paint();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _pixels.Dispose();
    }
}
