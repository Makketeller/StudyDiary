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

/// <summary>Keeps how large each text is shown in <c>settings.json</c>.</summary>
internal sealed class ZoomKeeper(AppSettings settings) : IZoomKeeper
{
    public int? PercentOf(string text) => settings.ZoomOf(text);

    public async Task RememberAsync(string text, int percent)
    {
        try
        {
            await settings.RememberZoomAsync(text, percent);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
