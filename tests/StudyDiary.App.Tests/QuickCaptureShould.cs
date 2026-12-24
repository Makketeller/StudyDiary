// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Tests;

public sealed class QuickCaptureShould : IDisposable
{
    private static readonly ShortcutKeys Suggested = ShortcutKeys.Suggested;
    private static readonly ShortcutKeys Other = new("J", Control: true, Alt: true);

    private readonly string _dataFolder = Directory.CreateTempSubdirectory("studydiary-tests-").FullName;
    private readonly FakeCaptureShortcut _system = new();

    public void Dispose() => Directory.Delete(_dataFolder, recursive: true);

    private string ProfileFolder => Path.Combine(_dataFolder, "profiles", "default");

    // A new one each time, as when the app starts.
    private async Task SetUpAsync() =>
        await new QuickCapture(
            _system, await AppSettings.LoadAsync(ProfileFolder), open: () => { }).SetUpKeysAsync();

    [Fact]
    public async Task HaveKeysFromTheFirstStart()
    {
        await SetUpAsync();

        Assert.Equal(Suggested, _system.Keys);
    }

    [Fact]
    public async Task LeaveKeysAwayThatTheUserRemoved()
    {
        await SetUpAsync();
        _system.Keys = null;

        await SetUpAsync();

        Assert.Null(_system.Keys);
    }

    [Fact]
    public async Task KeepTheKeysThereAreAndFollowTheProgram()
    {
        _system.Keys = Other;

        await SetUpAsync();

        Assert.Equal(Other, _system.Keys);
        Assert.Equal(1, _system.TimesFollowed);
    }

    [Fact]
    public async Task LeaveKeysAwayThatWereRemovedAfterAnOlderVersionSetThem()
    {
        _system.Keys = Other;
        await SetUpAsync();
        _system.Keys = null;

        await SetUpAsync();

        Assert.Null(_system.Keys);
    }

    [Fact]
    public async Task LeaveTheShortcutWithTheDiaryThatHasIt()
    {
        var system = new FakeCaptureShortcut { IsAnotherDiarys = true };

        await new QuickCapture(
            system, await AppSettings.LoadAsync(ProfileFolder), open: () => { }).SetUpKeysAsync();

        Assert.Null(system.Keys);
    }

    [Fact]
    public async Task TakeNoKeysFromAnotherProgram()
    {
        _system.Taken.Add(Suggested);

        await SetUpAsync();

        Assert.Null(_system.Keys);
    }

    [Fact]
    public async Task TryAgainAtTheNextStartWhenTheKeysCouldNotBeSet()
    {
        _system.Failure = new IOException("No such schema.");
        await SetUpAsync();
        _system.Failure = null;

        await SetUpAsync();

        Assert.Equal(Suggested, _system.Keys);
    }

    [Fact]
    public async Task SetNoKeysWhenTheSettingsCannotBeRead()
    {
        File.WriteAllText(Path.Combine(_dataFolder, "settings.json"), "not json");

        await SetUpAsync();

        Assert.Null(_system.Keys);
    }

    [Fact]
    public async Task KnowNoKeysWhenTheSystemWillNotSay()
    {
        _system.Failure = new IOException("No such schema.");
        var capture = new QuickCapture(
            _system, await AppSettings.LoadAsync(ProfileFolder), open: () => { });

        Assert.Null(await capture.FindKeysAsync());
    }
}
