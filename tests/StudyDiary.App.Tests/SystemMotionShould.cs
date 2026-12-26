// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


namespace StudyDiary.App.Tests;

public class SystemMotionShould
{
    [Theory]
    [InlineData("false\n", true)]
    [InlineData("true\n", false)]
    public async Task GoByWhatGnomeIsSetTo(string setting, bool expected)
    {
        IReadOnlyList<string>? asked = null;

        Assert.Equal(expected, await SystemMotion.IsReducedInGnomeAsync(arguments =>
        {
            asked = arguments;
            return Task.FromResult(setting);
        }));
        Assert.Equal(["get", "org.gnome.desktop.interface", "enable-animations"], asked);
    }

    [Fact]
    public async Task MoveWhereTheSettingCannotBeRead() =>
        Assert.False(await SystemMotion.IsReducedInGnomeAsync(_ => throw new IOException("No such key")));

    // On Windows this asks Windows itself, whose answer is the computer's own.
    [Fact]
    public async Task AnswerOnEverySystem() =>
        Assert.Null(await Record.ExceptionAsync(SystemMotion.IsReducedAsync));
}
