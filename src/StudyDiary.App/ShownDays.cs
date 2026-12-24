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

/// <summary>Keeps the days "Look back" has shown in <c>settings.json</c>.</summary>
internal sealed class ShownDays(AppSettings settings) : IShownDays
{
    public IReadOnlyDictionary<DateOnly, DateOnly> All => settings.ShownDays;

    public async Task RememberAsync(IReadOnlyDictionary<DateOnly, DateOnly> shown)
    {
        try
        {
            await settings.RememberShownDaysAsync(shown);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
