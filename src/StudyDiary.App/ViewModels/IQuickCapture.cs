// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What the diary knows of quick capture: how to open it, and which keys do so
/// from any program (DESIGN §9).
/// </summary>
public interface IQuickCapture
{
    /// <summary>Opens its window, or brings it to the front.</summary>
    void Open();

    /// <summary>The keys, or null for none or when the system won't say.</summary>
    Task<ShortcutKeys?> FindKeysAsync();
}
