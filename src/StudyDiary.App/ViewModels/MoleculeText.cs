// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How a molecule is written in a text: as markdown writes an image, with its
/// SMILES code where an image has its file, <c>![Toluene](smiles:Cc1ccccc1)</c>.
/// So the entry holds all of it, and other programs show its name.
/// </summary>
public static class MoleculeText
{
    private const string Scheme = "smiles:";

    /// <summary>The code in an image's address, or null when it is none.</summary>
    public static string? CodeIn(string? address) =>
        address is not null && address.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase) && address.Length > Scheme.Length
            ? address[Scheme.Length..]
            : null;

    // Markdown takes a backslash before a mark away, so each is written twice.
    internal static string AddressOf(string code) => Scheme + code.Replace(@"\", @"\\");
}
