// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>Counts how often it is opened, and has the keys it is given.</summary>
internal sealed class FakeQuickCapture : IQuickCapture
{
    public int TimesOpened { get; private set; }

    public ShortcutKeys? Keys { get; set; }

    public void Open() => TimesOpened++;

    public Task<ShortcutKeys?> FindKeysAsync() => Task.FromResult(Keys);
}
