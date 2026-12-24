// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.Tests;

public sealed class AppMenuShould : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("studydiary-tests-").FullName;
    private readonly FakeEntry _entry = new();

    // Two above, as in studydiary/profiles/default.
    private string Profile => Path.Combine(_folder, "profiles", "default");

    private string SettingsFile => Path.Combine(_folder, "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task BeOfferedOnceInTheLifeOfTheSettings()
    {
        var menu = await AMenu();
        Assert.True(menu.IsToBeOffered);

        await menu.RememberAnswerAsync();

        Assert.False((await AMenu()).IsToBeOffered);
    }

    // It can't know whether it has asked.
    [Fact]
    public async Task NotBeOfferedWhileTheSettingsCannotBeRead()
    {
        await File.WriteAllTextAsync(SettingsFile, "not json", TestContext.Current.CancellationToken);

        Assert.False((await AMenu()).IsToBeOffered);
    }

    [Fact]
    public async Task NotPutItselfInTheMenuWhenTheProgramStarts()
    {
        (await AMenu()).FollowProgram();

        Assert.False(_entry.Exists);
    }

    [Fact]
    public async Task MendAnEntryThatStartsAnotherFile()
    {
        (_entry.Exists, _entry.IsRight) = (true, false);

        (await AMenu()).FollowProgram();

        Assert.Equal(1, _entry.TimesWritten);
    }

    [Fact]
    public async Task LeaveAnEntryThatIsRightAlone()
    {
        (_entry.Exists, _entry.IsRight) = (true, true);

        (await AMenu()).FollowProgram();

        Assert.Equal(0, _entry.TimesWritten);
    }

    [Fact]
    public async Task SayNothingWhenAnEntryCannotBeMended()
    {
        (_entry.Exists, _entry.IsRight) = (true, false);
        _entry.Failure = new UnauthorizedAccessException();

        (await AMenu()).FollowProgram();

        Assert.Equal(0, _entry.TimesWritten);
    }

    private async Task<AppMenu> AMenu() => new(_entry, await AppSettings.LoadAsync(Profile));

    private sealed class FakeEntry : IAppMenuEntry
    {
        public string MenuName => "app menu";

        public bool Exists { get; set; }

        public bool IsRight { get; set; }

        public int TimesWritten { get; private set; }

        public Exception? Failure { get; set; }

        public void Write()
        {
            if (Failure is not null)
                throw Failure;

            TimesWritten++;
            (Exists, IsRight) = (true, true);
        }

        public void Remove() => Exists = false;
    }
}
