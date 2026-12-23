// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Xml.Linq;

namespace StudyDiary.App.Tests;

public class LookShould
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    // Two with one name compile, and the app then stops as it starts.
    [Fact]
    public void NameEachIconAndSizeOnce()
    {
        var look = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Look.axaml"));

        var names = look.Descendants().Attributes(Xaml + "Key").Select(name => name.Value).ToList();

        Assert.NotEmpty(names);
        Assert.Equal(names.Distinct(), names);
    }
}
