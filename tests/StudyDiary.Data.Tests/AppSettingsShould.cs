// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class AppSettingsShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private string SettingsPath => Path.Combine(_profile.Root, "settings.json");

    private Task<AppSettings> LoadAsync() => AppSettings.LoadAsync(_profile.Folder);

    [Fact]
    public async Task HaveNoBackupFolderUntilOneIsChosen()
    {
        var settings = await LoadAsync();

        Assert.Null(settings.AutomaticBackupFolder);
        Assert.False(settings.CouldNotBeRead);
        Assert.False(File.Exists(SettingsPath));
    }

    [Fact]
    public async Task RememberTheBackupFolder()
    {
        await (await LoadAsync()).SetAutomaticBackupFolderAsync(_profile.Chosen);

        Assert.Equal(_profile.Chosen, (await LoadAsync()).AutomaticBackupFolder);
    }

    // Someone looking for old backups points at the folder they are in.
    [Theory]
    [InlineData("StudyDiary backups")]
    [InlineData("StudyDiary backups", "default-3f2a9c1e")]
    public async Task TakeAFolderTheAppMadeForTheOneItIsIn(params string[] inside)
    {
        var chosen = Path.Combine([_profile.Chosen, .. inside]);

        await (await LoadAsync()).SetAutomaticBackupFolderAsync(chosen);

        Assert.Equal(_profile.Chosen, (await LoadAsync()).AutomaticBackupFolder);
    }

    [Fact]
    public async Task ForgetTheBackupFolderWhenItIsTurnedOff()
    {
        await (await LoadAsync()).SetAutomaticBackupFolderAsync(_profile.Chosen);
        await (await LoadAsync()).SetAutomaticBackupFolderAsync(null);

        Assert.Null((await LoadAsync()).AutomaticBackupFolder);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{ "automaticBackupFolder": 3 }""")]
    public async Task StartWithNothingSetWhenTheFileCannotBeRead(string content)
    {
        File.WriteAllText(SettingsPath, content);

        var settings = await LoadAsync();

        Assert.True(settings.CouldNotBeRead);
        Assert.Null(settings.AutomaticBackupFolder);
        Assert.Equal(content, File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task ReplaceAnUnreadableFileOnceASettingIsChosen()
    {
        File.WriteAllText(SettingsPath, "not json");
        var settings = await LoadAsync();

        await settings.SetAutomaticBackupFolderAsync(_profile.Chosen);

        Assert.False(settings.CouldNotBeRead);
        Assert.Equal(_profile.Chosen, (await LoadAsync()).AutomaticBackupFolder);
    }

    [Fact]
    public async Task KeepASettingFromAnotherVersion()
    {
        File.WriteAllText(SettingsPath, """{ "windowWidth": 900 }""");

        await (await LoadAsync()).SetAutomaticBackupFolderAsync(_profile.Chosen);

        Assert.Contains("\"windowWidth\": 900", File.ReadAllText(SettingsPath));
    }
}
