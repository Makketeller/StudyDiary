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

public class LostEntriesViewModelShould
{
    private static readonly BackupFile Yesterday = BackupFile.At("/copies/2026-12-21_09-05-00+0100.zip");
    private static readonly BackupFile October = BackupFile.At("/copies/2026-10-01_09-05-00+0200.zip");

    private readonly FakeDiaryKeeper _keeper = new();
    private readonly FakeFilePicker _files = new();
    private readonly List<LostEntryOffer> _broughtBack = [];
    private readonly ManualTimeProvider _clock =
        new(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.FromHours(1)));

    public LostEntriesViewModelShould()
    {
        _keeper.Copies.Add(new KeptCopy(Yesterday, "Automatic backup"));
        _keeper.Copies.Add(new KeptCopy(October, "StudyDiary's own copy"));
    }

    private async Task<LostEntriesViewModel> LostEntriesAsync()
    {
        var lost = new LostEntriesViewModel(_keeper, _files, _clock, _broughtBack.Add);
        await lost.LoadAsync();
        return lost;
    }

    // Logs when it is brought back.
    private LostEntryOffer Lost(string title) => Lost(Entry.Create(
        title, "", new DateOnly(2026, 9, 1), _clock.GetLocalNow()));

    private LostEntryOffer Lost(Entry entry) => new(entry, Paper: null, () =>
    {
        _keeper.Calls.Add($"bring back {entry.Title}");
        return Task.CompletedTask;
    });

    private static IEnumerable<string> TitlesIn(LostEntriesViewModel lost) =>
        lost.Rows.Select(row => row.Entry.Title);

    [Fact]
    public async Task LookThroughEveryCopyByItself()
    {
        _keeper.LostEntriesIn[Yesterday] = [Lost("Phonons")];
        _keeper.LostEntriesIn[October] = [Lost("Lenses")];

        var lost = await LostEntriesAsync();

        Assert.Equal(["Phonons", "Lenses"], TitlesIn(lost));
        Assert.Null(lost.Message);
        Assert.Null(lost.Problem);
    }

    // As it was last, with the reviews made since the older copy.
    [Fact]
    public async Task OfferAnEntryOnceFromTheNewestCopyThatHoldsIt()
    {
        var newer = Lost("Phonons");
        _keeper.LostEntriesIn[Yesterday] = [newer];
        _keeper.LostEntriesIn[October] = [Lost(newer.Entry)];

        var row = Assert.Single((await LostEntriesAsync()).Rows);

        Assert.Equal(
            "Written 1 September 2026, in the copy from yesterday at 09:05", row.Origin);
        await row.BringBackAsync();
        Assert.Same(newer, Assert.Single(_broughtBack));
    }

    // Everything in it would look deleted. It can still be chosen by itself.
    [Fact]
    public async Task LeaveOutTheBackupsOfAnotherDiaryUntilOneIsChosen()
    {
        var other = BackupFile.At("/copies/2026-11-01_09-05-00+0100.zip");
        _keeper.Copies.Add(new KeptCopy(other, "Automatic backup of an earlier or other diary", IsOfThisDiary: false));
        _keeper.LostEntriesIn[other] = [Lost("Not mine")];
        var lost = await LostEntriesAsync();
        Assert.Empty(lost.Rows);

        lost.Selected = lost.Choices[^1];

        Assert.Equal(["Not mine"], TitlesIn(lost));
    }

    [Fact]
    public async Task NameTheCopiesToChooseFrom() =>
        Assert.Equal(
            [
                "All copies of this diary",
                "Yesterday at 09:05, automatic backup",
                "2026-10-01 at 09:05, StudyDiary's own copy",
            ],
            (await LostEntriesAsync()).Choices.Select(choice => choice.Name));

    [Fact]
    public async Task LookInAFileFromElsewhere()
    {
        _files.Choice = Path.Combine(Path.GetTempPath(), "from my old laptop.zip");
        var lost = await LostEntriesAsync();
        _keeper.LostEntries.Add(Lost("Lenses"));

        await lost.ChooseFileAsync();

        Assert.Equal("from my old laptop.zip", lost.Selected!.Name);
        Assert.Equal(["Lenses"], TitlesIn(lost));
    }

    [Fact]
    public async Task SaySoWhenNothingIsGone()
    {
        var lost = await LostEntriesAsync();
        Assert.Equal("Every entry in your copies is still in your diary.", lost.Message);

        lost.Selected = lost.Choices[1];

        Assert.Equal(
            "Every entry in the copy from yesterday at 09:05 is still in your diary.", lost.Message);
    }

    [Fact]
    public async Task SaySoWhenThereIsNoCopyYet()
    {
        _keeper.Copies.Clear();

        Assert.Equal(
            "There is no copy of your diary to look in yet.", (await LostEntriesAsync()).Message);
    }

    [Fact]
    public async Task LeaveOutACopyThatCannotBeReadAndSaySo()
    {
        _keeper.Unreadable.Add(Yesterday);
        _keeper.LostEntriesIn[October] = [Lost("Lenses")];

        var lost = await LostEntriesAsync();

        Assert.Equal(["Lenses"], TitlesIn(lost));
        Assert.Equal("One copy couldn't be read, so it was left out.", lost.Problem);
    }

    [Fact]
    public async Task ExplainWhyTheChosenCopyCannotBeRead()
    {
        var lost = await LostEntriesAsync();
        _keeper.Check = new CopyCheck.Newer(9, 4);

        lost.Selected = lost.Choices[1];

        Assert.Contains("newer version", lost.Problem);
        Assert.Null(lost.Message);
    }

    // The row stays, or the next one's button would be under a double click.
    [Fact]
    public async Task BringAnEntryBackOnceAndKeepItsRow()
    {
        _keeper.LostEntriesIn[Yesterday] = [Lost("Phonons"), Lost("Lenses")];
        var lost = await LostEntriesAsync();

        await lost.Rows[0].BringBackAsync();
        await lost.Rows[0].BringBackAsync();

        Assert.Equal(["bring back Phonons"], _keeper.Calls);
        Assert.Equal([true, false], lost.Rows.Select(row => row.IsBack));
    }

    // Two lists would otherwise be mixed.
    [Fact]
    public async Task DropALookWhenAnotherCopyIsChosenMeanwhile()
    {
        var lost = await LostEntriesAsync();
        _keeper.LostEntriesIn[Yesterday] = [Lost("Phonons")];
        _keeper.LostEntriesIn[October] = [Lost("Lenses")];
        var look = new TaskCompletionSource();
        _keeper.Look = look.Task;
        lost.Selected = lost.Choices[1];
        _keeper.Look = null;

        lost.Selected = lost.Choices[2];
        look.SetResult();
        await Task.Yield();

        Assert.Equal(["Lenses"], TitlesIn(lost));
    }
}
