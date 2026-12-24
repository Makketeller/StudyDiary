// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;

namespace StudyDiary.App.Tests.ViewModels;

public class AutomaticBackupViewModelShould
{
    private readonly FakeDiaryKeeper _keeper = new() { BackupFolder = "/stick" };
    private readonly FakeFilePicker _files = new();
    private readonly ManualTimeProvider _clock =
        new(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.FromHours(1)));

    private AutomaticBackupViewModel ABackup() => new(_keeper, _files, _clock);

    [Fact]
    public async Task DoNothingUntilAFolderIsChosen()
    {
        _keeper.BackupFolder = null;
        var backup = ABackup();

        await backup.RunAsync();

        Assert.Empty(_keeper.Calls);
        Assert.False(backup.IsOn);
        Assert.Null(backup.Problem);
        Assert.Equal("Automatic backups are off", backup.Headline);
        Assert.StartsWith("Choose a folder", backup.Detail);
    }

    [Fact]
    public async Task SayWhereBackupsAreAndWhenTheNewestWasTaken()
    {
        _keeper.NewestBackup = new DateTime(2026, 12, 21, 9, 5, 0);
        var backup = ABackup();

        await backup.RunAsync();

        Assert.True(backup.IsWell);
        Assert.Equal("/stick", backup.Folder);
        Assert.Equal("Backups are working", backup.Headline);
        Assert.Equal("The newest is from yesterday at 09:05.", backup.Detail);
    }

    [Fact]
    public async Task NotCallItWorkingBeforeThereIsABackup()
    {
        var backup = ABackup();

        await backup.RunAsync();

        Assert.Equal("Automatic backups are on", backup.Headline);
        Assert.Equal("There is no backup of this diary yet.", backup.Detail);
    }

    // The date is how much would be lost with this disk.
    [Fact]
    public async Task SayWhenTheNewestWasTakenAfterAFailureToo()
    {
        _keeper.NewestBackup = new DateTime(2026, 12, 21, 9, 5, 0);
        var backup = ABackup();
        await backup.RunAsync();
        _keeper.Failure = new IOException("Full.");

        await backup.RunAsync();

        Assert.False(backup.IsWell);
        Assert.Equal("The last backup didn't work", backup.Headline);
        Assert.Equal(
            "Full. Your diary itself is saved as usual. The newest is from yesterday at 09:05.",
            backup.Detail);
    }

    // The old folder still gets its backups.
    [Fact]
    public async Task SayThatTheFolderStaysWhenItCannotBeChanged()
    {
        _files.Choice = "/synced";
        var backup = ABackup();
        await backup.RunAsync();
        _keeper.Failure = new IOException("Full.");

        await backup.ChooseFolderAsync();

        Assert.Equal("The folder wasn't changed", backup.Headline);
        Assert.Equal("The folder couldn't be remembered. Full.", backup.Detail);
        Assert.Equal("/stick", backup.Folder);
    }

    [Fact]
    public async Task SayWhatWentWrongAndThatTheDiaryIsSaved()
    {
        _keeper.Failure = new DirectoryNotFoundException("The folder /stick can't be found.");
        var backup = ABackup();

        await backup.RunAsync();

        Assert.Equal(
            "The automatic backup didn't work. The folder /stick can't be found. "
            + "Your diary itself is saved as usual.", backup.Problem);
    }

    [Fact]
    public async Task ForgetAProblemOnceABackupWorks()
    {
        _keeper.Failure = new IOException("Full.");
        var backup = ABackup();
        await backup.RunAsync();
        _keeper.Failure = null;

        await backup.RunAsync();

        Assert.Null(backup.Problem);
    }

    [Fact]
    public async Task LetABugThrough()
    {
        _keeper.Failure = new InvalidOperationException("A bug.");

        await Assert.ThrowsAsync<InvalidOperationException>(ABackup().RunAsync);
    }

    [Fact]
    public async Task BackUpOnceEachDayWhileTheAppStaysOpen()
    {
        _keeper.NewestBackup = new DateTime(2026, 12, 22, 9, 0, 0);
        var backup = ABackup();
        await backup.RunAsync();

        await backup.RunOnceADayAsync();
        Assert.Single(_keeper.Calls);

        _clock.Advance(TimeSpan.FromHours(12));
        await backup.RunOnceADayAsync();
        Assert.Equal(2, _keeper.Calls.Count);
    }

    [Fact]
    public async Task TryAgainTheSameDayAfterAFailure()
    {
        _keeper.NewestBackup = new DateTime(2026, 12, 22, 9, 0, 0);
        var backup = ABackup();
        await backup.RunAsync();
        _keeper.Failure = new IOException("Full.");
        await backup.RunAsync();

        await backup.RunOnceADayAsync();

        Assert.Equal(3, _keeper.Calls.Count);
    }

    [Fact]
    public async Task BackUpAsSoonAsAFolderIsChosen()
    {
        _keeper.BackupFolder = null;
        _files.Choice = "/synced";
        var backup = ABackup();

        await backup.ChooseFolderAsync();

        Assert.Equal(["set folder /synced", "back up automatically"], _keeper.Calls);
        Assert.True(backup.IsOn);
    }

    [Fact]
    public async Task ChangeNothingWhenChoosingIsCancelled()
    {
        _files.Choice = null;

        await ABackup().ChooseFolderAsync();

        Assert.Empty(_keeper.Calls);
    }

    [Fact]
    public async Task StopWhenTurnedOff()
    {
        var backup = ABackup();

        await backup.TurnOffAsync();
        await backup.RunAsync();

        Assert.Equal(["set folder "], _keeper.Calls);
        Assert.False(backup.IsOn);
    }

    [Fact]
    public async Task SayThatTheSettingsCannotBeRead()
    {
        _keeper.BackupFolder = null;
        _keeper.SettingsAreUnreadable = true;
        var backup = ABackup();

        await backup.RunAsync();

        Assert.Contains("automatic backups are off", backup.Problem);
    }
}
