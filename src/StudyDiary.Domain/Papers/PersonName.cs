// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Papers;

/// <summary>
/// An author, as a reference names one. A group, such as a collaboration, has
/// only a <paramref name="Last"/>.
/// </summary>
/// <param name="First">Given names or initials. May be empty.</param>
/// <param name="Last">The family name, with a "van" or "de" that belongs to it.</param>
public sealed record PersonName(string First, string Last)
{
    public override string ToString() => First == "" ? Last : $"{First} {Last}";
}
