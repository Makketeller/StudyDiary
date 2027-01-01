// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What a writing sheet has around its words: the panels beside it, how large
/// its texts are, and the computer's way to take a screenshot. The diary has
/// one set, so each stays as it was left from one entry to the next. There is
/// room for one panel at a time.
/// </summary>
public sealed class WritingPanels
{
    /// <param name="screenshots">Null where none can be taken from the sheet.</param>
    /// <param name="zooms">Null to begin at the usual size each time.</param>
    public WritingPanels(IScreenshots? screenshots = null, IZoomKeeper? zooms = null)
    {
        Screenshots = screenshots;
        Zoom = new WritingZoom(zooms);
        Symbols.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Symbols.IsOpen) && Symbols.IsOpen)
                Constants.IsOpen = false;
        };
        Constants.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Constants.IsOpen) && Constants.IsOpen)
                Symbols.IsOpen = false;
        };
    }

    public SymbolsViewModel Symbols { get; } = new();

    public ConstantsViewModel Constants { get; } = new();

    public WritingZoom Zoom { get; }

    public IScreenshots? Screenshots { get; }
}
