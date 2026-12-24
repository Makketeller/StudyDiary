// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class ShortcutKeysShould
{
    [Fact]
    public void ReadTheWayPeopleWriteThem()
    {
        Assert.Equal("Ctrl + Alt + N", ShortcutKeys.Suggested.ToString());
        Assert.Equal("Super + Shift + F9", new ShortcutKeys("F9", Shift: true, Super: true).ToString());
    }

    [Theory]
    [InlineData("N")]
    [InlineData("7")]
    [InlineData("F1")]
    [InlineData("F12")]
    public void BeSettableWithTwoKeysHeldDown(string key)
    {
        Assert.True(new ShortcutKeys(key, Control: true, Alt: true).CanBeSet);
        Assert.True(new ShortcutKeys(key, Control: true, Shift: true).CanBeSet);
        Assert.True(new ShortcutKeys(key, Super: true).CanBeSet);
    }

    [Fact]
    public void NotBeSettableWithOneOrNoneHeldDown()
    {
        Assert.False(new ShortcutKeys("N").CanBeSet);
        Assert.False(new ShortcutKeys("N", Shift: true).CanBeSet);
        // Every program's own shortcuts are of this kind.
        Assert.False(new ShortcutKeys("C", Control: true).CanBeSet);
        Assert.False(new ShortcutKeys("F4", Alt: true).CanBeSet);
    }

    [Theory]
    [InlineData("Space")]
    [InlineData("OemComma")]
    [InlineData("NumPad5")]
    [InlineData("F13")]
    [InlineData("F0")]
    [InlineData("Finish")]
    [InlineData("n")]
    public void NotBeSettableWithOtherKeys(string key) =>
        Assert.False(new ShortcutKeys(key, Control: true, Alt: true).CanBeSet);
}
