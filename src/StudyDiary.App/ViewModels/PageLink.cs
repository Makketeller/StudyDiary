// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
namespace StudyDiary.App.ViewModels;

/// <summary>A link on a page: to a place in the same paper, or to the web.</summary>
/// <param name="Area">Where it is clicked.</param>
/// <param name="To">Null for one to the web.</param>
/// <param name="Address">Null for one inside the paper.</param>
public sealed record PageLink(PageRect Area, PdfPlace? To, Uri? Address);

/// <summary>
/// A place in a PDF the way the PDF says it, which counts from the bottom of a
/// page that may be turned. <see cref="IPdfDocument.LocateAsync"/> says where
/// that is.
/// </summary>
/// <param name="Page">Counted from 1.</param>
/// <param name="Y">Null where only the page is meant.</param>
public sealed record PdfPlace(int Page, double X = 0, double? Y = null);

/// <summary>A line of a PDF's own table of contents.</summary>
/// <param name="Depth">0 for a chapter, 1 for a section in it.</param>
/// <param name="To">Null for one that leads nowhere.</param>
public sealed record OutlineItem(string Title, int Depth, PdfPlace? To);
