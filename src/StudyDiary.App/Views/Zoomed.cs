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
using Avalonia.VisualTree;

namespace StudyDiary.App.Views;

/// <summary>
/// Something to read, larger or smaller as a whole: words, formulas, pictures
/// and the space between them (DESIGN §10). Lines are broken anew where the
/// page has no room for them, so nothing has to be scrolled to sideways.
/// </summary>
public sealed class Zoomed : LayoutTransformControl
{
    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<Zoomed, double>(nameof(Zoom), 1);

    public static readonly StyledProperty<double> LineWidthProperty =
        AvaloniaProperty.Register<Zoomed, double>(nameof(LineWidth), double.PositiveInfinity);

    /// <summary>1 for the usual size.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>The widest it gets at the usual size. Larger text gets more, so its lines stay as long.</summary>
    public double LineWidth
    {
        get => GetValue(LineWidthProperty);
        set => SetValue(LineWidthProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LineWidthProperty)
            MaxWidth = LineWidth * Zoom;
        else if (change.Property == ZoomProperty)
            KeptPlace.While(this.FindAncestorOfType<ScrollViewer>(), () =>
            {
                MaxWidth = LineWidth * Zoom;
                LayoutTransform = Zoom == 1 ? null : new ScaleTransform(Zoom, Zoom);
            });
    }
}
