// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One part of an entry's text, as it is to be drawn. These say what the text
/// is and nothing about how it looks, and no library's types are in them.
/// </summary>
public abstract record TextBlockPart
{
    /// <summary>
    /// Whether two parts say the same. The records' own equality does not know:
    /// an <see cref="ImmutableArray{T}"/> is equal only to itself.
    /// </summary>
    public bool IsSameAs(TextBlockPart other) => (this, other) switch
    {
        (ProsePart a, ProsePart b) => a.Pieces.SequenceEqual(b.Pieces),
        (HeadingPart a, HeadingPart b) => a.Level == b.Level && a.Pieces.SequenceEqual(b.Pieces),
        (QuotePart a, QuotePart b) => AreSame(a.Parts, b.Parts),
        (ListPart a, ListPart b) => a.Items.Length == b.Items.Length
            && a.Items.Zip(b.Items).All(pair => pair.First.Mark == pair.Second.Mark && AreSame(pair.First.Parts, pair.Second.Parts)),
        (ImagePart a, ImagePart b) => a.Name == b.Name && a.Label == b.Label && a.Hidden.SequenceEqual(b.Hidden),
        _ => Equals(other),
    };

    private static bool AreSame(ImmutableArray<TextBlockPart> a, ImmutableArray<TextBlockPart> b) =>
        a.Length == b.Length && a.Zip(b).All(pair => pair.First.IsSameAs(pair.Second));
}

/// <summary>
/// Running text. Paragraphs after each other are one part, with an empty line
/// between them, so a selection can reach across them.
/// </summary>
public sealed record ProsePart(ImmutableArray<TextPiece> Pieces) : TextBlockPart;

/// <param name="Level">1 for the largest, up to 6.</param>
public sealed record HeadingPart(int Level, ImmutableArray<TextPiece> Pieces) : TextBlockPart;

public sealed record ListPart(ImmutableArray<ListItemPart> Items) : TextBlockPart;

/// <param name="Mark">What stands before it: a bullet, or its number.</param>
public sealed record ListItemPart(string Mark, ImmutableArray<TextBlockPart> Parts);

public sealed record QuotePart(ImmutableArray<TextBlockPart> Parts) : TextBlockPart;

/// <param name="Language">What was written after the ``` that opens it, or null.</param>
public sealed record CodePart(string Code, string? Language = null) : TextBlockPart;

/// <summary>A formula on lines of its own.</summary>
/// <param name="Typed">As it was written, dollar signs included.</param>
public sealed record FormulaPart(string Latex, string Typed) : TextBlockPart;

/// <param name="Name">The attachment's name (<see cref="Data.AttachmentName"/>).</param>
/// <param name="Label">What the user knows the image by.</param>
public sealed record ImagePart(string Name, string Label) : TextBlockPart
{
    /// <summary>What of it review covers. Usually nothing.</summary>
    public ImmutableArray<HiddenPart> Hidden { get; init; } = [];
}

/// <summary>A drawn molecule.</summary>
/// <param name="Code">Its SMILES code (<see cref="MoleculeReader"/>).</param>
/// <param name="Label">What the user knows it by. A page never shows it, since it may be the answer.</param>
public sealed record MoleculePart(string Code, string Label) : TextBlockPart;

/// <summary>A graph drawn from formulas.</summary>
/// <param name="Code">What to draw (<see cref="GraphText"/>).</param>
/// <param name="Label">What the user knows it by. A page never shows it, since it may be the answer.</param>
public sealed record GraphPart(string Code, string Label) : TextBlockPart;

/// <summary>A line across the page.</summary>
public sealed record RulePart : TextBlockPart;

/// <summary>
/// Some words in one style. A line break is a "\n" in the text.
/// </summary>
/// <param name="Address">Where a click goes, or null for words that are no link.</param>
/// <param name="Latex">
/// The formula this is, or null for words. Its text is then the formula as it
/// was written, dollar signs included.
/// </param>
public sealed record TextPiece(string Text, TextStyle Style = TextStyle.Plain, Uri? Address = null, string? Latex = null);

[Flags]
public enum TextStyle
{
    Plain = 0,
    Bold = 1,
    Italic = 2,
    Code = 4,
}
