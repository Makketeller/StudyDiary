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
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.Tests.ViewModels;

public class YourDataViewModelShould
{
    private readonly FakeDiaryKeeper _keeper = new();
    private readonly FakeFilePicker _files = new() { Choice = "/chosen" };
    private readonly List<LostEntryOffer> _broughtBack = [];
    private readonly ManualTimeProvider _clock =
        new(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.FromHours(1)));

    private int _finished;

    private async Task<YourDataViewModel> YourDataAsync(
        ShownEntries? shown = null, bool hasLog = false)
    {
        _keeper.Copies.Add(new KeptCopy(
            BackupFile.At("/copies/2026-12-21_09-05-00+0100.zip"), "Automatic backup"));
        var yourData = new YourDataViewModel(
            _keeper, _files, _clock, new AutomaticBackupViewModel(_keeper, _files, _clock),
            shown, hasLog, _broughtBack.Add, finished: () => _finished++);
        await yourData.LoadAsync();
        return yourData;
    }

    // One lost entry, logging when it is brought back.
    private LostEntryOffer ALostEntry()
    {
        var entry = Entry.Create(
            "Phonons", "", new DateOnly(2026, 12, 1), _clock.GetLocalNow());
        return new LostEntryOffer(entry, Paper: null, () =>
        {
            _keeper.Calls.Add("bring back");
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task ShowTheFolderAndTheSizesOfWhatIsKept()
    {
        var yourData = await YourDataAsync();

        Assert.Equal("/data/profiles/default", yourData.Folder);
        Assert.Equal("2 kB", Assert.Single(yourData.KeptFolders).Size);
    }

    [Fact]
    public async Task BackUpToTheChosenFileAndSayWhere()
    {
        var yourData = await YourDataAsync();

        await yourData.BackUpAsync();

        Assert.Equal("StudyDiary 2026-12-22.zip", _files.SuggestedName);
        Assert.Equal(["back up to /chosen"], _keeper.Calls);
        Assert.Equal("Your diary is backed up in /chosen.", yourData.OutMessage);
    }

    [Fact]
    public async Task ExportToANewFolderAndSayWhere()
    {
        var yourData = await YourDataAsync();

        await yourData.ExportAsync();

        Assert.Equal("Your entries are text files in /chosen/export.", yourData.OutMessage);
        Assert.Null(_keeper.Exported);
    }

    [Fact]
    public async Task ExportOnlyWhatTheListShowsWhenAsked()
    {
        var ids = new HashSet<Guid> { Guid.NewGuid() };
        var yourData = await YourDataAsync(new ShownEntries("Filter: #physics", ids));
        Assert.Equal("Filter: #physics", yourData.Filter);

        await yourData.ExportShownAsync();

        Assert.Equal(ids, _keeper.Exported);
    }

    // The plain button keeps its meaning whatever the list shows.
    [Fact]
    public async Task ExportEverythingFromAFilteredListToo()
    {
        var yourData = await YourDataAsync(new ShownEntries("Filter: #physics", new HashSet<Guid>()));

        await yourData.ExportAsync();

        Assert.Null(_keeper.Exported);
    }

    [Fact]
    public async Task DoNothingWhenChoosingIsCancelled()
    {
        _files.Choice = null;
        var yourData = await YourDataAsync();

        await yourData.BackUpAsync();
        await yourData.ExportAsync();

        Assert.Empty(_keeper.Calls);
        Assert.Null(yourData.OutMessage);
    }

    [Fact]
    public async Task SayWhatWentWrongAndLetTheUserTryAgain()
    {
        _keeper.Failure = new IOException("No space left on device.");
        var yourData = await YourDataAsync();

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
        var yourData = await YourDataAsync();

        await yourData.RevealFolderAsync();

        Assert.Contains(yourData.Folder, yourData.OutMessage);
    }

    // After a lost disk, choosing the old folder is all it takes to see the
    // old diary's backups.
    [Fact]
    public async Task ListTheBackupsOfAFolderOnceItIsChosen()
    {
        var yourData = await YourDataAsync();
        _keeper.Copies.Add(new KeptCopy(
            BackupFile.At("/chosen/2026-12-20_09-05-00+0100.zip"), "Automatic backup"));

        await yourData.ChooseBackupFolderAsync();

        Assert.Equal(2, yourData.Copies.Rows.Count);
    }

    [Fact]
    public async Task BringBackAnEntryOnceAndTellTheDiary()
    {
        var lost = ALostEntry();
        _keeper.LostEntries.Add(lost);
        var yourData = await YourDataAsync();
        yourData.Copies.Selected = yourData.Copies.Rows[0];
        await yourData.FindLostEntriesAsync();
        yourData.SelectedLostEntry = yourData.LostEntries[0];

        await yourData.BringBackAsync();

        Assert.Equal(["bring back"], _keeper.Calls);
        Assert.Equal([lost], _broughtBack);
        Assert.Empty(yourData.LostEntries);
        await Assert.ThrowsAsync<InvalidOperationException>(yourData.BringBackAsync);
    }

    [Fact]
    public async Task SaySoWhenNothingInACopyIsGone()
    {
        var yourData = await YourDataAsync();
        yourData.Copies.Selected = yourData.Copies.Rows[0];

        await yourData.FindLostEntriesAsync();

        Assert.Equal(
            "Every entry in the copy from yesterday at 09:05 is still in your diary.",
            yourData.LostMessage);
    }

    // The entries found are of the copy that was selected.
    [Fact]
    public async Task ForgetWhatItFoundWhenAnotherCopyIsSelected()
    {
        _keeper.LostEntries.Add(ALostEntry());
        var yourData = await YourDataAsync();
        yourData.Copies.Selected = yourData.Copies.Rows[0];
        await yourData.FindLostEntriesAsync();

        yourData.Copies.Selected = null;

        Assert.Empty(yourData.LostEntries);
        Assert.Null(yourData.LostMessage);
    }

    [Fact]
    public async Task ExplainACopyThatCannotBeRead()
    {
        _keeper.Check = new CopyCheck.Newer(9, 4);
        var yourData = await YourDataAsync();
        yourData.Copies.Selected = yourData.Copies.Rows[0];

        await yourData.FindLostEntriesAsync();

        Assert.Contains("newer version", yourData.LostMessage);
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
        var yourData = await YourDataAsync(hasLog: true);

        await yourData.ExportLogAsync();

        Assert.Equal(["export log to /chosen"], _keeper.Calls);
        Assert.Contains("/chosen/log", yourData.OutMessage);
    }

    [Fact]
    public async Task OfferNoLogExportWhileTheLogIsEmpty() =>
        Assert.False((await YourDataAsync(hasLog: false)).HasLog);
}
