// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// Everything in a diary: its entries, its daily log and its papers. The
/// diary's screen takes this, and hands each part of itself only what it needs
/// (ARCHITECTURE).
/// </summary>
public interface IDiaryStore : IEntryStore, IDayLogStore, IPaperStore;
