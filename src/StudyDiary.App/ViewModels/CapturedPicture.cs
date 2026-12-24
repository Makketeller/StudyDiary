// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>A picture beside the words of a thought, until both are one entry.</summary>
/// <param name="reference">What stands for it in the entry.</param>
public sealed class CapturedPicture(string reference, Action<CapturedPicture> removed)
{
    public string Reference { get; } = reference;

    public void Remove() => removed(this);
}
