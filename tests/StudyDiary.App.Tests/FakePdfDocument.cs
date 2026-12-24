// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>Five pages of 600 by 800 points, empty until a test writes on them.</summary>
internal sealed class FakePdfDocument : IPdfDocument
{
    public ImmutableArray<PageSize> Pages { get; } = [.. Enumerable.Repeat(new PageSize(600, 800), 5)];

    public Dictionary<int, PageText> Texts { get; } = [];

    public bool IsDisposed { get; private set; }

    /// <summary>What was cut out, in order.</summary>
    public List<ImmutableArray<PagePart>> CutOuts { get; } = [];

    /// <summary>Awaited before a picture is ready, when set.</summary>
    public Task? Delay { get; set; }

    public Task<PageText> ReadTextAsync(int page, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        return Task.FromResult(Texts.GetValueOrDefault(page, PageText.Empty));
    }

    public async Task<string> ReadWordsAsync(int page, CancellationToken cancel = default) =>
        (await ReadTextAsync(page, cancel)).Words;

    public ImmutableArray<OutlineItem> Outline { get; set; } = [];

    public Task<ImmutableArray<PageLink>> ReadLinksAsync(int page, CancellationToken cancel = default) =>
        Task.FromResult(ImmutableArray<PageLink>.Empty);

    public Task<ImmutableArray<OutlineItem>> ReadOutlineAsync(CancellationToken cancel = default) =>
        Task.FromResult(Outline);

    /// <summary>Counted from the bottom of a page that is not turned.</summary>
    public Task<PagePoint?> LocateAsync(PdfPlace place, CancellationToken cancel = default) =>
        Task.FromResult<PagePoint?>(place.Y is { } y ? new(place.X, Pages[place.Page - 1].Height - y) : null);

    public Task DrawAsync(int page, PageRect part, Pixels target, CancellationToken cancel = default) =>
        Task.CompletedTask;

    public async Task<byte[]> CutOutAsync(ImmutableArray<PagePart> parts, CancellationToken cancel = default)
    {
        CutOuts.Add(parts);
        if (Delay is not null)
            await Delay;

        return [(byte)parts[0].Page, (byte)CutOuts.Count];
    }

    public void Dispose() => IsDisposed = true;
}
