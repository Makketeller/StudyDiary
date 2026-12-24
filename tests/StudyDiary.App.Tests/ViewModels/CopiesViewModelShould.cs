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

public class CopiesViewModelShould
{
    private readonly FakeDiaryKeeper _keeper = new();
    private readonly FakeFilePicker _files = new();
    private readonly ManualTimeProvider _clock =
        new(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.FromHours(1)));

    private static KeptCopy ACopy(string name) =>
        new(BackupFile.At($"/copies/{name}.zip"), "Automatic backup");

    private async Task<CopiesViewModel> CopiesAsync()
    {
        _keeper.Copies.Add(ACopy("2026-12-21_09-05-00+0100"));
        _keeper.Copies.Add(ACopy("2026-10-01_09-05-00+0200"));
        var copies = new CopiesViewModel(_keeper, _files, _clock, _keeper.DiaryName);
        await copies.LoadAsync();
        return copies;
    }

    private async Task<CopiesViewModel> CopiesWithTheFirstSelectedAsync()
    {
        var copies = await CopiesAsync();
        copies.Selected = copies.Rows[0];
        return copies;
    }

    [Fact]
    public async Task ListWhenEachCopyWasTaken() =>
        Assert.Equal(
            ["yesterday at 09:05", "2026-10-01 at 09:05"],
            (await CopiesAsync()).Rows.Select(row => row.When));

    [Fact]
    public async Task ListTheCopiesAsTheyAreNowWhenOpenedAgain()
    {
        var copies = await CopiesWithTheFirstSelectedAsync();
        _keeper.Copies.RemoveAt(0);

        await copies.LoadAsync();

        Assert.Equal("2026-10-01 at 09:05", Assert.Single(copies.Rows).When);
        Assert.False(copies.CanUseSelected);
    }

    [Fact]
    public async Task AskBeforeRestoringAndNameTheDiary()
    {
        var copies = await CopiesWithTheFirstSelectedAsync();

        await copies.AskToRestoreAsync();

        Assert.StartsWith(
            "Replace everything in \"Physics\" with the copy from yesterday at 09:05?",
            copies.Question);
        Assert.Empty(_keeper.Calls);
    }

    [Fact]
    public async Task RestoreTheCopyTheQuestionIsAboutOnce()
    {
        var copies = await CopiesWithTheFirstSelectedAsync();
        await copies.AskToRestoreAsync();

        await copies.RestoreAsync();

        Assert.Equal(["restore 2026-12-21"], _keeper.Calls);
        await Assert.ThrowsAsync<InvalidOperationException>(copies.RestoreAsync);
    }

    [Fact]
    public async Task RestoreNothingWhenCancelled()
    {
        var copies = await CopiesWithTheFirstSelectedAsync();
        await copies.AskToRestoreAsync();

        copies.CancelRestore();

        Assert.Null(copies.Question);
        Assert.Empty(_keeper.Calls);
    }

    // The question names one copy, so choosing another must not leave it up.
    [Fact]
    public async Task DropTheQuestionWhenAnotherCopyIsSelected()
    {
        var copies = await CopiesWithTheFirstSelectedAsync();
        await copies.AskToRestoreAsync();

        copies.Selected = copies.Rows[1];

        Assert.Null(copies.Question);
    }

    [Fact]
    public async Task ExplainADamagedCopyInsteadOfAsking()
    {
        _keeper.Check = new CopyCheck.Refused(
            new DamageDetail("letter.zip", null, null, "letter.zip is not a StudyDiary backup."));
        var copies = await CopiesWithTheFirstSelectedAsync();

        await copies.AskToRestoreAsync();

        Assert.Null(copies.Question);
        Assert.Contains("letter.zip is not a StudyDiary backup.", copies.Problem);
    }

    [Fact]
    public async Task ExplainANewerCopyInsteadOfAsking()
    {
        _keeper.Check = new CopyCheck.Newer(9, 4);
        var copies = await CopiesWithTheFirstSelectedAsync();

        await copies.AskToRestoreAsync();

        Assert.Null(copies.Question);
        Assert.Contains("newer version", copies.Problem);
    }

    [Fact]
    public async Task SelectABackupTheUserPointsAt()
    {
        _files.Choice = Path.Combine(Path.GetTempPath(), "from my old laptop.zip");
        var copies = await CopiesAsync();

        await copies.ChooseFileAsync();

        Assert.Equal(3, copies.Rows.Count);
        Assert.Equal("from my old laptop.zip", copies.Selected!.Kind);
        Assert.True(copies.CanUseSelected);
    }
}
