// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;

namespace StudyDiary.App.ViewModels;

/// <summary>What the buttons for larger and smaller work on: one text, or several at once.</summary>
public interface IZoom : INotifyPropertyChanged
{
    /// <summary>How large it is now, such as "110%".</summary>
    string Text { get; }

    bool CanBeLarger { get; }

    bool CanBeSmaller { get; }

    void Larger();

    void Smaller();

    /// <summary>Back to 100%.</summary>
    void Reset();
}
