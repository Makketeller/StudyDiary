// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.Data;

/// <summary>
/// Where papers are kept (DESIGN §9). Apart from <see cref="IEntryStore"/>, as
/// the daily log is: a review shows an entry's source and can change no paper.
/// Await every call, as there.
/// </summary>
public interface IPaperStore
{
    /// <summary>
    /// Every paper, in no promised order. The papers are the caller's own, as
    /// entries are.
    /// </summary>
    Task<IReadOnlyList<Paper>> GetPapersAsync();

    IPaperFiles PaperFiles { get; }

    IPaperTexts PaperTexts { get; }

    /// <summary>Keeps a new paper.</summary>
    /// <exception cref="InvalidOperationException">
    /// A paper with this id is already held. Nothing is changed.
    /// </exception>
    Task AddPaperAsync(Paper paper);

    /// <summary>Replaces the held paper that has this id.</summary>
    /// <exception cref="KeyNotFoundException">
    /// No paper with this id is held. Nothing is changed.
    /// </exception>
    Task UpdatePaperAsync(Paper paper);

    /// <summary>
    /// Removes a paper and replaces the entries written from it, whose sources
    /// no longer link to it, all in one save. Its PDF stays on disk: the app
    /// deletes nothing it did not make (DESIGN §7).
    /// </summary>
    /// <exception cref="KeyNotFoundException">
    /// The paper or one of the entries is not held. Nothing is changed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// An entry would still link to the paper. Nothing is changed.
    /// </exception>
    Task DeletePaperAsync(Guid id, IReadOnlyList<Entry> writtenFromIt);
}
