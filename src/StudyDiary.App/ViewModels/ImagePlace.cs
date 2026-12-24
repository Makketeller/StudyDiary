// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>Where one of the diary's images stands in a text.</summary>
/// <param name="Open">Where it begins.</param>
/// <param name="AfterName">Right after its name, where a title can begin.</param>
/// <param name="Close">The bracket that ends it.</param>
public readonly record struct ImagePlace(string Name, int Open, int AfterName, int Close);
