// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Reflection;
using Avalonia.Controls;
using Avalonia.Input;
using StudyDiary.App.ViewModels;
using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class DiaryKeysShould
{
    // Help has a list of its own, in words, which a new key is easily left out of.
    [Fact]
    public void AllBeInHelp()
    {
        var told = ShortcutGroup.All.SelectMany(group => group.Shortcuts).Select(shortcut => shortcut.Keys).ToHashSet();
        var keys = typeof(DiaryKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => DiaryKeys.Written((KeyGesture)field.GetValue(null)!).Replace("Delete", "Del"));

        Assert.All(keys, key => Assert.Contains(key, told));
    }

    [Fact]
    public void SayMoreUnderTheKeyWhereThereIsMore()
    {
        var button = new Button();

        DiaryKeys.Tell(button, "Review", DiaryKeys.Review, "How it is mixed.");

        Assert.Equal("Review (Ctrl+R)\nHow it is mixed.", ToolTip.GetTip(button));
    }
}
