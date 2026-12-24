// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// An entry the diary no longer holds, and the function that brings it back,
/// paired like <see cref="CopyOffer"/> (ARCHITECTURE).
/// </summary>
/// <param name="Paper">
/// The one it came from, when the diary has lost that too: it comes back with
/// the entry.
/// </param>
public sealed record LostEntryOffer(Entry Entry, Paper? Paper, Func<Task> BringBack);
