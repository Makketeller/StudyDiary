// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A few words of an entry in the diary's list, with its formulas drawn. A
/// click on them chooses the entry, so unlike <see cref="LinkedText"/> they
/// cannot be selected and hold no links.
/// </summary>
public sealed class ListLine : TextBlock
{
    public static readonly StyledProperty<ImmutableArray<TextPiece>> PiecesProperty =
        AvaloniaProperty.Register<ListLine, ImmutableArray<TextPiece>>(nameof(Pieces), []);

    public ImmutableArray<TextPiece> Pieces
    {
        get => GetValue(PiecesProperty);
        set => SetValue(PiecesProperty, value);
    }

    // Takes no room until there is something in it.
    public ListLine() => IsVisible = false;

    // Styled as the control it extends.
    protected override Type StyleKeyOverride => typeof(TextBlock);

    // The list uses a row's controls again for another entry, so this may
    // happen many times.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PiecesProperty)
            return;

        Inlines!.Clear();
        Inlines.AddRange(Pieces.Select(Drawn));
        Classes.Set("formulas", Inlines.OfType<InlineUIContainer>().Any());
        IsVisible = !Pieces.IsEmpty;
    }

    // A formula that cannot be drawn is shown as typed. The entry's page says
    // what is wrong with it.
    internal static Inline Drawn(TextPiece piece) =>
        piece.Latex is not null && Formula.TryDraw(piece.Latex, isOnItsOwn: false, out _) is { } formula
            ? new InlineUIContainer(formula)
            : LinkedText.Words(piece);
}
