// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// An image on its way into an entry, from a file or the clipboard.
/// </summary>
/// <param name="Label">What the user knows it by. Only ever shown (DESIGN §7).</param>
public sealed record NewImage(string Label, Func<Task<Stream>> OpenAsync)
{
    /// <summary>What of it review covers. Usually nothing.</summary>
    public ImmutableArray<HiddenPart> Hidden { get; init; } = [];
}
