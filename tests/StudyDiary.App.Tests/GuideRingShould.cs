// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Xml.Linq;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

public class GuideRingShould
{
    // A guide that says "press this" while nothing is marked compiles, and is
    // then only seen by whoever is lost already.
    [Fact]
    public void HaveSomethingToGoRoundForEachTarget()
    {
        var marked = Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "Views"), "*.axaml")
            .SelectMany(view => XDocument.Load(view).Descendants().Attributes())
            .Where(attribute => attribute.Name.LocalName == "GuideRing.Marks")
            .Select(attribute => attribute.Value)
            .ToHashSet();

        Assert.Equal(Enum.GetNames<GuideTarget>().Order(), marked.Order());
    }
}
