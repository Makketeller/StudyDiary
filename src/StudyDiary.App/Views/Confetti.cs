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
/// The confetti of a dance (DESIGN §10), behind the words and never in the way
/// of a click. <see cref="PuffDancer"/> moves it along.
/// </summary>
public sealed class Confetti : Control
{
    public static readonly StyledProperty<TimeSpan> SinceProperty =
        AvaloniaProperty.Register<Confetti, TimeSpan>(nameof(Since));

    // Puff's own colours and those of its clothes: they are bright in every theme.
    private static readonly Color[] Colours =
    [
        Color.Parse("#FFC94D"), Color.Parse("#F0684F"), Color.Parse("#6FB7F2"),
        Color.Parse("#43A98D"), Color.Parse("#8C7BE8"), Color.Parse("#FF9DB5"),
    ];

    private static readonly Rect Paper = new(-6, -3.5, 12, 7);

    static Confetti()
    {
        AffectsRender<Confetti>(SinceProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<Confetti>(false);
    }

    /// <summary>What was thrown, or nothing.</summary>
    public IReadOnlyList<ConfettiPiece> Pieces { get; set; } = [];

    /// <summary>Where it is thrown from, here.</summary>
    public Point From { get; set; }

    /// <summary>How long ago the dance began.</summary>
    public TimeSpan Since
    {
        get => GetValue(SinceProperty);
        set => SetValue(SinceProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        foreach (var piece in Pieces)
        {
            if (piece.At(Since) is not { } now)
                continue;

            var from = piece.Across is { } across ? new Point(across * Bounds.Width, -10) : From;
            using var _ = context.PushTransform(
                Matrix.CreateScale(now.Width, 1) * Matrix.CreateRotation(Matrix.ToRadians(now.Turn))
                * Matrix.CreateTranslation(from.X + now.X, from.Y + now.Y));
            context.FillRectangle(new ImmutableSolidColorBrush(Colours[piece.Colour], now.Strength), Paper, 1);
        }
    }
}
