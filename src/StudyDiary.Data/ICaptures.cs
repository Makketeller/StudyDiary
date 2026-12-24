// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Data;

/// <summary>
/// Where quick capture leaves a thought for the diary to take in. It never
/// opens the diary, which another window may have open (DESIGN §9).
/// </summary>
/// <remarks>
/// A full disk or a denied permission is an <see cref="IOException"/> or
/// <see cref="UnauthorizedAccessException"/>. Nothing was kept, so the caller
/// says so and holds on to the words.
/// </remarks>
public interface ICaptures
{
    /// <summary>The images, which go straight to where the diary has its own.</summary>
    IAttachments Attachments { get; }

    /// <summary>Keeps the text of a new entry until the diary takes it in.</summary>
    Task KeepAsync(Entry entry);

    /// <summary>The same for a new post in the daily log.</summary>
    Task KeepAsync(DayLog post);

    /// <summary>
    /// Keeps words that were not saved for the next time, after any that
    /// another window has left.
    /// </summary>
    Task KeepUnfinishedAsync(UnfinishedCapture words);

    /// <summary>
    /// Hands over the words kept by <see cref="KeepUnfinishedAsync"/>, or
    /// none. They are the caller's from then on, so that two windows
    /// never both have them.
    /// </summary>
    Task<UnfinishedCapture> TakeUnfinishedAsync();
}
