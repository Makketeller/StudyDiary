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
public abstract record TextBlockPart;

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

public sealed record CodePart(string Code) : TextBlockPart;

/// <param name="Name">The attachment's name (<see cref="Data.AttachmentName"/>).</param>
/// <param name="Label">What the user knows the image by.</param>
public sealed record ImagePart(string Name, string Label) : TextBlockPart;

/// <summary>A line across the page.</summary>
public sealed record RulePart : TextBlockPart;

/// <summary>
/// Some words in one style. A line break is a "\n" in the text.
/// </summary>
/// <param name="Address">Where a click goes, or null for words that are no link.</param>
public sealed record TextPiece(string Text, TextStyle Style = TextStyle.Plain, Uri? Address = null);

[Flags]
public enum TextStyle
{
    Plain = 0,
    Bold = 1,
    Italic = 2,
    Code = 4,
}
