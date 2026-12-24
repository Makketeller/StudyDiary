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
/// An entry that a copy holds and the diary no longer does (DESIGN §7). App
/// reads the entry and hands this back; its review history stays in Data.
/// </summary>
public sealed class LostEntry
{
    internal LostEntry(Entry entry, EntryDto dto, PaperDto? paper, DiaryCopy copy)
    {
        Entry = entry;
        Dto = dto;
        PaperDto = paper;
        Paper = paper is null ? null : PaperMapping.ToPapers([paper])[0];
        Copy = copy;
    }

    public Entry Entry { get; }

    /// <summary>
    /// The paper it came from, as the copy holds it, or null for none. It comes
    /// back with the entry when the diary no longer has it.
    /// </summary>
    public Paper? Paper { get; }

    internal EntryDto Dto { get; }

    internal PaperDto? PaperDto { get; }

    // Where it was found, which may hold its images too.
    internal DiaryCopy Copy { get; }
}
