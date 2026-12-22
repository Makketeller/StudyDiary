// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Entries;

/// <summary>
/// A label for finding an entry, one word without the '#'. Capitals are
/// kept but not compared: DFT and dft are the same tag (DESIGN §10).
/// Never read by scheduling (DESIGN §2).
/// </summary>
public sealed record Tag(string Name)
{
    private readonly string _name = ValidatedName(Name);

    public string Name
    {
        get => _name;
        init => _name = ValidatedName(value);
    }

    // Written by hand because a record compares its text exactly.
    public bool Equals(Tag? other) =>
        other is not null && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

    private static string ValidatedName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(Name));

        if (name.StartsWith('#') || name.Contains(',') || name.Any(char.IsWhiteSpace))
            throw new ArgumentException(
                $"\"{name}\" can't be a tag: a tag has no spaces or commas, and no # in front.",
                nameof(Name));

        return name;
    }
}
