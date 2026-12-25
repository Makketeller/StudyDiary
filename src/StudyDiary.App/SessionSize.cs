// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App;

/// <summary>Keeps the size of a session in the settings.</summary>
internal sealed class SessionSize(AppSettings settings) : ISessionSize
{
    public int Entries => SessionSizes.From(settings.SessionSize);

    public Task UseAsync(int entries) => settings.SetSessionSizeAsync(entries);
}
