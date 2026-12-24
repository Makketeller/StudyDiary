// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>A paper's details in words, the same on every screen.</summary>
internal static class PaperText
{
    private const int MostAuthorsInAList = 2;

    // Some papers have thousands.
    private const int MostAuthorsOnAPage = 10;

    private const string Between = " · ";

    /// <summary>Such as "Anna Author, Bo Author · 2024", or empty.</summary>
    public static string Short(BibTeXReference? reference) => reference is null
        ? ""
        : Join(Authors(reference, MostAuthorsInAList, shownOfMore: 1), reference.Year);

    /// <summary>The same with more authors and where it was published.</summary>
    public static string Full(BibTeXReference? reference) => reference is null
        ? ""
        : Join(
            Authors(reference, MostAuthorsOnAPage, MostAuthorsOnAPage), reference.PublishedIn, reference.Year);

    private static string Authors(BibTeXReference reference, int most, int shownOfMore)
    {
        var isWhole = reference.Authors.Length <= most && !reference.HasMoreAuthors;
        var names = string.Join(", ", reference.Authors.Take(
            reference.Authors.Length <= most ? most : shownOfMore));

        return isWhole || names == "" ? names : $"{names} and others";
    }

    private static string Join(params string?[] parts) =>
        string.Join(Between, parts.Where(part => !string.IsNullOrEmpty(part)));
}
