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
/// An open PDF. An interface, so that view models are tested without the engine
/// (ARCHITECTURE). Pages are counted from 1, as a source counts them (DESIGN
/// §9), and the parts of one are in points.
/// </summary>
/// <remarks>
/// The engine does one thing at a time, so everything here is awaited in turn.
/// Closed while something waits, that ends with an
/// <see cref="OperationCanceledException"/>.
/// </remarks>
public interface IPdfDocument : IDisposable
{
    /// <summary>The size of each page, from the first.</summary>
    ImmutableArray<PageSize> Pages { get; }

    Task<PageText> ReadTextAsync(int page, CancellationToken cancel = default);

    /// <summary>
    /// The text of a page as it reads, for going through a whole document:
    /// nothing of the page is kept for later.
    /// </summary>
    Task<string> ReadWordsAsync(int page, CancellationToken cancel = default);

    /// <summary>
    /// The links on a page. Only those that lead somewhere: one that would
    /// start a program or open a file is left out.
    /// </summary>
    Task<ImmutableArray<PageLink>> ReadLinksAsync(int page, CancellationToken cancel = default);

    /// <summary>Its table of contents, in order, or nothing when it has none.</summary>
    Task<ImmutableArray<OutlineItem>> ReadOutlineAsync(CancellationToken cancel = default);

    /// <summary>Where on its page a place is, or null where only the page is meant.</summary>
    Task<PagePoint?> LocateAsync(PdfPlace place, CancellationToken cancel = default);

    /// <summary>
    /// Draws a part of a page so that it fills the pixels. They must stay where
    /// they are until this is done.
    /// </summary>
    Task DrawAsync(int page, PageRect part, Pixels target, CancellationToken cancel = default);

    /// <summary>
    /// Parts of pages as one PNG, under each other and sharp enough to keep.
    /// </summary>
    Task<byte[]> CutOutAsync(ImmutableArray<PagePart> parts, CancellationToken cancel = default);
}

/// <summary>
/// Memory for a picture: four bytes a pixel, blue, green, red and one unused.
/// </summary>
/// <param name="Stride">How many bytes from one row to the next.</param>
public readonly record struct Pixels(nint Address, int Width, int Height, int Stride);
