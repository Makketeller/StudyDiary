// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The panels beside the writing sheet. The diary has one set, so each stays
/// as it was left from one entry to the next. There is room for one at a time.
/// </summary>
public sealed class WritingPanels
{
    public WritingPanels()
    {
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
}
