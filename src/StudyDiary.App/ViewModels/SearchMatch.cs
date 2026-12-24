// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>How near a found word is to the one looked for, the nearest first.</summary>
public enum Nearness
{
    /// <summary>A word that is it or begins with it: "edges" for "edge".</summary>
    Word,

    /// <summary>Further into a word: "knowledge" for "edge".</summary>
    WithinAWord,

    /// <summary>A word spelled almost like it.</summary>
    CloseSpelling,

    /// <summary>A word that begins almost like it: "topological" for "topolgic".</summary>
    CloseBeginning,
}

/// <summary>One place where a word was found.</summary>
/// <param name="Word">Which of the words looked for, from 0.</param>
public readonly record struct FoundPlace(TextRange Range, int Word);

/// <summary>Where all the words of a search are, in some texts that belong together.</summary>
/// <param name="Nearness">That of the word found least well.</param>
/// <param name="Places">For each text its places, from first to last.</param>
public sealed record SearchMatch(Nearness Nearness, ImmutableArray<ImmutableArray<FoundPlace>> Places);
