// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>The way from an old day to the one written before or after it.</summary>
/// <param name="Name">How far it is, such as "Two days later".</param>
/// <param name="Preview">The first line written on it.</param>
public sealed record LookBackStep(DateOnly Day, string Name, ImmutableArray<TextPiece> Preview)
{
    // A record compares its parts, but an ImmutableArray only tells whether it
    // is the very same array and not whether it holds the same.
    public bool Equals(LookBackStep? other) =>
        other is not null && Day == other.Day && Name == other.Name && Preview.SequenceEqual(other.Preview);

    public override int GetHashCode() => HashCode.Combine(Day, Name);
}
