// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Data;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The words inside the papers. Each PDF is gone through once, and what it says
/// is kept on disk for the next time (DESIGN §9).
/// </summary>
internal sealed class PaperTexts(IPaperStore store, IPaperOpener opener)
{
    // By the name of the PDF: another one chosen for the paper has another.
    private ImmutableDictionary<string, Held> _held = ImmutableDictionary<string, Held>.Empty;
    private Task _preparing = Task.CompletedTask;

    /// <param name="Problem">Why there are no words, or null.</param>
    private sealed record Held(ImmutableArray<SearchedText> Pages, string? Problem = null);

    /// <summary>How many of the PDFs are gone through, or null when none is waiting.</summary>
    public (int Done, int Of)? Progress { get; private set; }

    /// <summary>The text of each page. Empty while there is none to be had.</summary>
    public ImmutableArray<SearchedText> PagesOf(Paper paper) => HeldOf(paper)?.Pages ?? [];

    /// <summary>Why the paper cannot be searched inside, or null.</summary>
    public string? ProblemWith(Paper paper) => HeldOf(paper)?.Problem;

    private Held? HeldOf(Paper paper) =>
        paper.Pdf is { } pdf ? _held.GetValueOrDefault(pdf.Name) : null;

    /// <summary>
    /// Tries again what did not work. A file that was missing may be back.
    /// </summary>
    public void ForgetProblems() => _held = _held.RemoveRange(
        _held.Where(held => held.Value.Problem is not null).Select(held => held.Key));

    /// <summary>
    /// Makes every paper ready to be searched. Asked again meanwhile, the first
    /// call also does what came since.
    /// </summary>
    /// <param name="papers">The papers there are, asked for anew each time.</param>
    /// <param name="changed">Told each time there is more to search.</param>
    public Task PrepareAsync(Func<IReadOnlyList<Paper>> papers, Action changed) =>
        _preparing.IsCompleted ? _preparing = PrepareAllAsync(papers, changed) : _preparing;

    private async Task PrepareAllAsync(Func<IReadOnlyList<Paper>> papers, Action changed)
    {
        store.PaperTexts.KeepOnly(Names().ToHashSet());
        while (Waiting() is { Count: > 0 } waiting)
        {
            _held = _held.SetItems(await Task.Run(() => ReadKeptAsync(waiting)));
            changed();

            if (waiting.Where(IsWaiting).ToList() is { Count: > 0 } missing)
                await TakeOutAsync(missing, changed);
        }

        IEnumerable<string> Names() => papers().Select(paper => paper.Pdf?.Name).OfType<string>();

        List<string> Waiting() => [.. Names().Where(IsWaiting)];

        bool IsWaiting(string name) => !_held.ContainsKey(name);
    }

    private async Task<Dictionary<string, Held>> ReadKeptAsync(IEnumerable<string> names)
    {
        var kept = new Dictionary<string, Held>();
        foreach (var name in names)
        {
            if (await store.PaperTexts.ReadAsync(name) is { } pages)
                kept[name] = Of(pages);
        }

        return kept;
    }

    private async Task TakeOutAsync(List<string> names, Action changed)
    {
        try
        {
            for (var i = 0; i < names.Count; i++)
            {
                Progress = (i, names.Count);
                changed();
                // All of it away from the window: a thesis comes back page by
                // page, and typing would wait behind them.
                var name = names[i];
                var text = await Task.Run(() => TakeOutAsync(name));
                _held = _held.SetItem(name, text);
            }
        }
        finally
        {
            Progress = null;
            changed();
        }
    }

    private async Task<Held> TakeOutAsync(string name)
    {
        if (store.PaperFiles.Find(name) is not { } file)
            return new([], "its PDF is missing");

        switch (await opener.OpenAsync(file))
        {
            case PdfOpening.Opened { Document: var document }:
                using (document)
                {
                    var pages = new List<string>();
                    for (var page = 1; page <= document.Pages.Length; page++)
                        pages.Add(await document.ReadWordsAsync(page));

                    await KeepAsync(name, pages);
                    return Of(pages);
                }

            // The password is asked for in the reader and kept nowhere (DESIGN §9).
            case PdfOpening.Locked:
                return new([], "its PDF is locked with a password");

            default:
                return new([], "its PDF can't be read");
        }
    }

    // Not worth a word when it fails: it is taken out again the next time.
    private async Task KeepAsync(string name, List<string> pages)
    {
        try
        {
            await store.PaperTexts.KeepAsync(name, pages);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    private static Held Of(IReadOnlyList<string> pages) => pages.All(string.IsNullOrWhiteSpace)
        ? new([], "its pages are pictures")
        : new([.. pages.Select(page => new SearchedText(page))]);
}
