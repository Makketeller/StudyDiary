// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What came of opening a PDF: the document, or why there is none.
/// </summary>
public abstract record PdfOpening
{
    private PdfOpening()
    {
    }

    public sealed record Opened(IPdfDocument Document) : PdfOpening;

    /// <summary>It needs a password, or another one than it was given.</summary>
    public sealed record Locked : PdfOpening;

    /// <param name="Reason">A sentence.</param>
    public sealed record Refused(string Reason) : PdfOpening;
}
