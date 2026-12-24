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

/// <summary>Some text with the found words in it lit up, and its formulas drawn.</summary>
public sealed class SnippetText : TextBlock
{
    public static readonly StyledProperty<ImmutableArray<SnippetPiece>> PiecesProperty =
        AvaloniaProperty.Register<SnippetText, ImmutableArray<SnippetPiece>>(nameof(Pieces), []);

    public ImmutableArray<SnippetPiece> Pieces
    {
        get => GetValue(PiecesProperty);
        set => SetValue(PiecesProperty, value);
    }

    // Styled as the control it extends.
    protected override Type StyleKeyOverride => typeof(TextBlock);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PiecesProperty)
            return;

        Inlines!.Clear();
        Inlines.AddRange(Pieces.Select(Drawn));
        Classes.Set("formulas", Inlines.OfType<InlineUIContainer>().Any());
    }

    private static Inline Drawn(SnippetPiece piece)
    {
        if (piece.Latex is not null)
            return ListLine.Drawn(new TextPiece(piece.Text, Latex: piece.Latex));

        var run = new Run(piece.Text);
        if (piece.IsFound)
            run.Classes.Add("found");
        return run;
    }
}
