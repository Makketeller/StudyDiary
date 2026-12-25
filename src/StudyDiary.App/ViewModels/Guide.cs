// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>What a guide says now.</summary>
/// <param name="Target">What it points at, or null.</param>
/// <param name="Button">
/// The button that goes on, or null where using the app does.
/// </param>
public sealed record GuideLine(string Text, GuideTarget? Target = null, string? Button = null);

/// <summary>
/// One step of a guide. It never waits for a click it has asked for: it looks
/// at the diary, says what fits, and is over once there is nothing more to say.
/// So it can't be lost by someone who goes about it another way.
/// </summary>
/// <param name="Begin">
/// Begins the step, and gives the function that is asked again whenever
/// something in the diary changes. It answers null when the step is done.
/// </param>
public sealed record GuideStep(Func<DiaryViewModel, Func<GuideLine?>> Begin);

public enum GuideKind
{
    QuickStart,
    Chapter,

    /// <summary>A line of Help beside what it is about.</summary>
    Topic,

    Tip,
}

/// <param name="Name">What the box calls it.</param>
/// <param name="Key">What a chapter is remembered by, which never changes.</param>
public sealed record Guide(GuideKind Kind, string Name, ImmutableArray<GuideStep> Steps, string? Key = null);
