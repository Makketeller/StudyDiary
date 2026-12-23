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

/// <summary>
/// Opens papers with PDFium, and keeps where each was left in the settings.
/// </summary>
internal sealed class PaperOpener(AppSettings settings) : IPaperOpener
{
    public async Task<PdfOpening> OpenAsync(string file, string? password = null)
    {
        try
        {
            return await PdfiumDocument.OpenAsync(file, password);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return new PdfOpening.Refused(e.Message);
        }
    }

    public ReadingPlace? PlaceIn(Guid paperId) => settings.PlaceIn(paperId);

    public async Task RememberAsync(Guid paperId, ReadingPlace place)
    {
        try
        {
            await settings.RememberPlaceAsync(paperId, place);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
