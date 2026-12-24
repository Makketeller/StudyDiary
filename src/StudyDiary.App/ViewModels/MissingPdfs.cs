// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What to say when a restored diary lacks PDFs, as after an automatic backup
/// that was moved without the folder beside it (DESIGN §7).
/// </summary>
internal static class MissingPdfs
{
    private const int MostNamed = 5;

    /// <summary>The papers whose PDF is gone, by name, or null for none.</summary>
    public static string? Notice(IEnumerable<Paper> papers, IPaperFiles files)
    {
        var missing = papers
            .Where(paper => paper.Pdf is { } pdf && files.Find(pdf.Name) is null)
            .Select(paper => MarkdownReader.PlainFirstLine(paper.FullName))
            .ToList();
        if (missing.Count == 0)
            return null;

        var names = string.Join("; ", missing.Take(MostNamed))
            + (missing.Count > MostNamed ? $"; and {missing.Count - MostNamed} more" : "");

        return "Your diary is restored, but these papers came back without their PDFs: "
            + $"{names}. Everything you wrote from them is here. "
            + "You can choose a PDF again with Edit, on the paper's page.";
    }
}
