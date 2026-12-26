// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;
using StudyDiary.Data.Tests;

namespace StudyDiary.App.Tests.ViewModels;

public class YourDataViewModelShould
{
    private readonly FakeDiaryKeeper _keeper = new();
    private readonly FakeFilePicker _files = new() { Choice = "/chosen" };
    private readonly ManualTimeProvider _clock =
        new(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.FromHours(1)));

    private YourDataViewModel YourData(ShownEntries? shown = null, bool hasLog = false) => new(
        _keeper, _files, _clock, new AutomaticBackupViewModel(_keeper, _files, _clock),
        shown: () => shown, hasLog: () => hasLog, broughtBack: _ => { });

    [Fact]
    public async Task OpenOnePartAtATimeAndGoBack()
    {
        var yourData = YourData();
        Assert.True(yourData.ShowsOverview);
        Assert.Null(yourData.Heading);

        await yourData.OpenCopiesAsync();
        Assert.True(yourData.ShowsCopies);
        Assert.False(yourData.ShowsOverview);
        Assert.Equal("Go back to an earlier copy", yourData.Heading);

        yourData.ShowOverview();
        Assert.True(yourData.ShowsOverview);
        Assert.False(yourData.ShowsCopies);
    }

    [Fact]
    public async Task LeaveWhatWasSaidOnThePartItIsAbout()
    {
        var yourData = YourData();
        yourData.OpenTextFiles();
        await yourData.ExportAsync();

        yourData.ShowOverview();

        Assert.Null(yourData.OutMessage);
    }

    [Fact]
    public async Task ShowTheFolderAndTheSizesOfWhatIsKept()
    {
        _keeper.KeptFolders.Add(new KeptFolder("/data/papers", "PDFs", 0));
        var yourData = YourData();

        await yourData.OpenFoldersAsync();

        Assert.Equal("/data/profiles/default", yourData.Folder);
        Assert.Equal("2 kB", Assert.Single(yourData.KeptFolders).Size);
    }

    [Fact]
    public async Task BackUpToTheChosenFileAndSayWhere()
    {
        var yourData = YourData();

        await yourData.BackUpAsync();

        Assert.Equal("Inse 2026-12-22.zip", _files.SuggestedName);
        Assert.Equal(["back up to /chosen"], _keeper.Calls);
        Assert.Equal("Your diary is backed up in /chosen. Keep it as one file: Inse opens it as it is, without extracting.", yourData.OutMessage);
    }

    [Fact]
    public async Task ExportToANewFolderAndSayWhere()
    {
        var yourData = YourData();

        await yourData.ExportAsync();

        Assert.Equal("Your entries are text files in /chosen/export.", yourData.OutMessage);
        Assert.Null(_keeper.Exported);
    }

    [Fact]
    public async Task ExportOnlyWhatTheListShowsWhenAsked()
    {
        var ids = new HashSet<Guid> { Guid.NewGuid() };
        var yourData = YourData(new ShownEntries("Filter: #physics", ids));
        yourData.OpenTextFiles();
        Assert.Equal("Filter: #physics", yourData.Filter);

        await yourData.ExportShownAsync();

        Assert.Equal(ids, _keeper.Exported);
    }

    // The plain button keeps its meaning whatever the list shows.
    [Fact]
    public async Task ExportEverythingFromAFilteredListToo()
    {
        var yourData = YourData(new ShownEntries("Filter: #physics", new HashSet<Guid>()));

        await yourData.ExportAsync();

        Assert.Null(_keeper.Exported);
    }

    [Fact]
    public async Task DoNothingWhenChoosingIsCancelled()
    {
        _files.Choice = null;
        var yourData = YourData();

        await yourData.BackUpAsync();
        await yourData.ExportAsync();

        Assert.Empty(_keeper.Calls);
        Assert.Null(yourData.OutMessage);
    }

    [Fact]
    public async Task SayWhatWentWrongAndLetTheUserTryAgain()
    {
        _keeper.Failure = new IOException("No space left on device.");
        var yourData = YourData();

        await yourData.BackUpAsync();

        Assert.Equal(
            "The backup didn't work. No space left on device. Your diary itself is unchanged.",
            yourData.OutMessage);
        Assert.True(yourData.CanAct);
    }

    [Fact]
    public async Task ShowThePathWhenTheFileManagerWillNotOpen()
    {
        _files.CanOpenFolders = false;
        var yourData = YourData();

        await yourData.RevealAsync("/data/damaged");

        Assert.Contains("/data/damaged", yourData.OutMessage);
    }

    // After a lost disk, choosing the old folder is all it takes to see the
    // old diary's backups.
    [Fact]
    public async Task ListTheBackupsOfAFolderOnceItIsChosen()
    {
        var yourData = YourData();
        _keeper.Copies.Add(new KeptCopy(
            BackupFile.At("/chosen/2026-12-20_09-05-00+0100.zip"), "Automatic backup"));

        await yourData.AutomaticBackup.ChooseFolderAsync();
        await yourData.OpenCopiesAsync();

        Assert.Single(yourData.Copies.Rows);
    }

    [Theory]
    [InlineData(0, "empty")]
    [InlineData(40, "0.1 kB")]
    [InlineData(12_340, "12.3 kB")]
    [InlineData(5_000_000, "5 MB")]
    public void ShowASizeInUnitsPeopleRead(long bytes, string size) =>
        Assert.Equal(size, new KeptFolder("/x", "x", bytes).Size);

    [Fact]
    public async Task ExportTheDailyLogApartFromTheEntries()
    {
        _files.Choice = "/chosen";
        var yourData = YourData(hasLog: true);

        await yourData.ExportLogAsync();

        Assert.Equal(["export log to /chosen"], _keeper.Calls);
        Assert.Contains("/chosen/log", yourData.OutMessage);
    }

    [Fact]
    public void OfferNoLogExportWhileTheLogIsEmpty() =>
        Assert.False(YourData(hasLog: false).HasLog);

    [Fact]
    public async Task KeepAsManyOwnCopiesAsChosen()
    {
        var yourData = YourData();
        Assert.Equal(25, yourData.OwnCopiesKept);

        await yourData.KeepOwnCopiesAsync(50);

        Assert.Equal(50, yourData.OwnCopiesKept);
        Assert.Null(yourData.OutMessage);
    }

    // The list says null while it is being taken down.
    [Fact]
    public async Task NotTakeAListWithoutAChoiceForOne()
    {
        await YourData().KeepOwnCopiesAsync(null);

        Assert.Empty(_keeper.Calls);
    }

    [Fact]
    public async Task SayWhenTheNumberOfOwnCopiesCouldNotBeRemembered()
    {
        _keeper.Failure = new IOException("The disk is full.");
        var yourData = YourData();

        await yourData.KeepOwnCopiesAsync(50);

        Assert.Equal("Your choice couldn't be remembered. The disk is full.", yourData.OutMessage);
    }
}
