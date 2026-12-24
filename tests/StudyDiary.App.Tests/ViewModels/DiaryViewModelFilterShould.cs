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
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class DiaryViewModelFilterShould
{
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));

    private readonly ManualTimeProvider _clock = new(Now);

    // Newest first: A and B today, C and D yesterday. A and C are physics.
    private readonly Entry[] _entries =
    [
        AnEntry("A", Now, "physics"),
        AnEntry("B", Now.AddMinutes(-10)),
        AnEntry("C", Now.AddDays(-1), "physics"),
        AnEntry("D", Now.AddDays(-1).AddMinutes(-10), "lab"),
    ];

    private static Entry AnEntry(string title, DateTimeOffset createdAt, params string[] tags)
    {
        var entry = Entry.Create(
            title, "Body", DateOnly.FromDateTime(createdAt.DateTime), createdAt);
        entry.SetTags(tags.Select(name => new Tag(name)));
        return entry;
    }

    private Task<DiaryViewModel> ADiary(FakeDiaryKeeper? keeper = null) =>
        DiaryViewModel.LoadAsync(
            new InMemoryEntryStore(_entries), _clock, new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), keeper ?? new FakeDiaryKeeper(),
            new FakeFilePicker { Choice = "/chosen" }, new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture());

    private static IEnumerable<string> TitlesOf(DiaryViewModel diary) =>
        diary.Rows.Select(row => row.Title);

    private Task ChangeTheOnlyLabTag(DiaryViewModel diary)
    {
        diary.SelectedEntry = _entries[3];
        diary.StartTagging();
        diary.Tagging!.Tags = "exam";
        return diary.Tagging.SaveAsync();
    }

    [Fact]
    public async Task StartWithEveryEntry()
    {
        var diary = await ADiary();

        Assert.False(diary.Filter.IsOn);
        Assert.Equal(["A", "B", "C", "D"], TitlesOf(diary));
    }

    [Fact]
    public async Task ShowOnlyTheEntriesOfATag()
    {
        var diary = await ADiary();
        var announced = new List<string?>();
        diary.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        diary.ShowTag(new Tag("physics"));

        Assert.Equal(["A", "C"], TitlesOf(diary));
        Assert.Equal(4, diary.Entries.Count);
        Assert.Contains(nameof(DiaryViewModel.Rows), announced);
    }

    [Fact]
    public async Task HeadEachDayAmongTheEntriesShown()
    {
        var diary = await ADiary();

        diary.ShowTag(new Tag("lab"));

        Assert.Equal("Thursday 8 October", Assert.Single(diary.Rows).DayHeading);
    }

    [Fact]
    public async Task KeepTheChosenEntryWhileItMatches()
    {
        var diary = await ADiary();
        diary.SelectedEntry = _entries[2];

        diary.ShowTag(new Tag("physics"));

        Assert.Same(_entries[2], diary.SelectedEntry);
    }

    [Fact]
    public async Task ChooseTheFirstMatchOtherwise()
    {
        var diary = await ADiary();

        diary.Filter.Words = "#lab";

        Assert.Equal("D", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task SayWhenNothingMatches()
    {
        var diary = await ADiary();

        diary.Filter.Words = "phonon";

        Assert.Empty(diary.Rows);
        Assert.Null(diary.SelectedRow);
        Assert.Equal("No entry matches the filter.", diary.EmptyPageText);
    }

    [Fact]
    public async Task ShowTheWholeDiaryAgain()
    {
        var diary = await ADiary();
        diary.ShowTag(new Tag("lab"));

        diary.ShowWholeDiary();

        Assert.Equal(["A", "B", "C", "D"], TitlesOf(diary));
        Assert.Equal("D", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task KeepAnEntryInSightWhileItLosesTheTagAskedFor()
    {
        var diary = await ADiary();
        diary.ShowTag(new Tag("physics"));
        diary.StartTagging();
        diary.Tagging!.Tags = "";

        await diary.Tagging.SaveAsync();

        Assert.Equal(["A", "C"], TitlesOf(diary));
        Assert.Equal("A", diary.SelectedRow?.Title);
        Assert.Empty(diary.SelectedRow!.Tags);
    }

    [Fact]
    public async Task TurnTheFilterOffForANewEntryItWouldHide()
    {
        var diary = await ADiary();
        diary.ShowTag(new Tag("physics"));
        diary.StartNewEntry();
        diary.Writing!.Title = "New";

        await diary.Writing.SaveAsync();

        Assert.False(diary.Filter.IsOn);
        Assert.Equal(["New", "A", "B", "C", "D"], TitlesOf(diary));
        Assert.Equal("New", diary.SelectedRow?.Title);
    }

    [Fact]
    public async Task KeepTheFilterForANewEntryThatMatches()
    {
        var diary = await ADiary();
        diary.ShowTag(new Tag("physics"));
        diary.StartNewEntry();
        diary.Writing!.Title = "New";
        diary.Writing.Tags = "physics";

        await diary.Writing.SaveAsync();

        Assert.Equal(["New", "A", "C"], TitlesOf(diary));
        Assert.Equal(["Today", null, "Thursday 8 October"], diary.Rows.Select(row => row.DayHeading));
    }

    [Fact]
    public async Task PassTheHeadingOnWhenAShownEntryIsDeleted()
    {
        var diary = await ADiary();
        diary.Filter.Tags.Single(choice => choice.Name == "#physics").Turn();
        diary.Filter.Tags.Single(choice => choice.Name == "#lab").Turn();
        diary.Filter.AnyTagWillDo = true;
        diary.SelectedEntry = _entries[2];
        diary.AskToDeleteEntry();

        await diary.DeleteEntryAsync();

        Assert.Equal(["A", "D"], TitlesOf(diary));
        Assert.Equal("Thursday 8 October", diary.Rows[1].DayHeading);
    }

    [Fact]
    public async Task OfferATagAsSoonAsAnEntryHasIt()
    {
        var diary = await ADiary();
        diary.StartTagging();
        diary.Tagging!.Tags = "physics exam";

        await diary.Tagging.SaveAsync();

        Assert.Equal(["#exam", "#lab", "#physics"], diary.Filter.Tags.Select(tag => tag.Name));
    }

    [Fact]
    public async Task ForgetATagWithItsLastEntry()
    {
        var diary = await ADiary();
        await ChangeTheOnlyLabTag(diary);

        Assert.Equal(["#exam", "#physics"], diary.Filter.Tags.Select(tag => tag.Name));
    }

    [Fact]
    public async Task ForgetATagWithoutEntriesOnceNobodyAsksForIt()
    {
        var diary = await ADiary();
        diary.ShowTag(new Tag("lab"));
        await ChangeTheOnlyLabTag(diary);
        Assert.Equal(["#exam", "#lab", "#physics"], diary.Filter.Tags.Select(tag => tag.Name));

        diary.Filter.Tags.Single(tag => tag.Name == "#lab").ToggleAlone();

        Assert.Equal(["#exam", "#physics"], diary.Filter.Tags.Select(tag => tag.Name));
        Assert.Equal(["A", "B", "C", "D"], TitlesOf(diary));
    }

    [Fact]
    public async Task AskAgainWhatTodayIsOnANewDay()
    {
        var diary = await ADiary();
        diary.Filter.Written.Selected = diary.Filter.Written.Choices
            .Single(choice => choice.Range == DayRange.Today);
        Assert.Equal(["A", "B"], TitlesOf(diary));
        _clock.Advance(TimeSpan.FromDays(1));

        diary.NoticeANewDay();

        Assert.Empty(diary.Rows);
    }

    [Fact]
    public async Task HandYourDataWhatTheListShows()
    {
        var keeper = new FakeDiaryKeeper();
        var diary = await ADiary(keeper);
        await diary.OpenYourDataAsync();
        Assert.Null(diary.YourData!.Filter);
        diary.YourData.Finish();
        diary.ShowTag(new Tag("physics"));

        await diary.OpenYourDataAsync();
        await diary.YourData.ExportShownAsync();

        Assert.Equal("Filter: #physics", diary.YourData.Filter);
        Assert.Equal(
            [_entries[0].Id, _entries[2].Id],
            _entries.Select(entry => entry.Id).Where(keeper.Exported!.Contains));
    }

    [Fact]
    public async Task PutAnEntryThatCameBackAmongTheOnesShown()
    {
        var back = AnEntry("Back", Now.AddHours(-5), "physics");
        var keeper = new FakeDiaryKeeper();
        keeper.Copies.Add(new KeptCopy(BackupFile.At("/2026-10-02_10-00-00+0000.zip"), "Backup"));
        keeper.LostEntries.Add(new LostEntryOffer(back, Paper: null, () => Task.CompletedTask));
        var diary = await ADiary(keeper);
        diary.ShowTag(new Tag("physics"));
        await diary.OpenYourDataAsync();
        var yourData = diary.YourData!;
        yourData.Copies.Selected = yourData.Copies.Rows[0];
        await yourData.FindLostEntriesAsync();
        yourData.SelectedLostEntry = yourData.LostEntries[0];

        await yourData.BringBackAsync();

        Assert.Equal(["A", "Back", "C"], TitlesOf(diary));
    }
}
