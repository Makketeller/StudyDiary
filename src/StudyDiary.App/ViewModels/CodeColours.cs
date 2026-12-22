// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The colours of code, which are the same in every dark theme and in every
/// light one (DESIGN §10). Comments are in the theme's own Muted.
/// </summary>
public sealed record CodeColours(string Keyword, string Text, string Number)
{
    public static CodeColours OnDark { get; } = new("#C9A6FF", "#9CD67E", "#FFB86B");

    public static CodeColours OnLight { get; } = new("#7B2CBF", "#1F6B2E", "#944000");
}
