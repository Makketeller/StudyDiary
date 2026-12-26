// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class NewerViewModelShould
{
    [Fact]
    public void NotTakeAFormatForAVersionOfTheApp()
    {
        var details = new NewerViewModel(fileSchemaVersion: 28, supportedSchemaVersion: 27).Details;

        Assert.Matches(@"^This is Inse \d+\.\d+\.\d+\. ", details);
        Assert.EndsWith("It reads diaries up to format 27, and this one is in format 28.", details);
    }
}
