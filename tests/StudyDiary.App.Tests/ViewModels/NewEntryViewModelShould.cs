// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class NewEntryViewModelShould
{
    // 00:30 at +02:00: still the 8th in UTC, so a day taken from UTC is wrong.
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));

    private readonly InMemoryEntryStore _store = new([]);

    [Theory]
    [InlineData("", "", false)]
    [InlineData("   ", "\n", false)]
    [InlineData("Q", "", true)]
    [InlineData("", "A", true)]
    [InlineData("Q", "A", true)]
    public async Task OfferToSaveOnlyWithATitleOrABody(string title, string body, bool canSave)
    {
        var writing = await ANewEntry();

        writing.Title = title;
        writing.Body = body;

        Assert.Equal(canSave, writing.CanSave);
    }

    [Theory]
    [InlineData("Q", "")]
    [InlineData("", "A")]
    public async Task AnnounceThatSavingBecamePossible(string title, string body)
    {
        var writing = await ANewEntry();
        var announced = new List<string?>();
        writing.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        writing.Title = title;
        writing.Body = body;

        Assert.Contains(nameof(NewEntryViewModel.CanSave), announced);
    }

    [Fact]
    public async Task NotCountTagsAsSomethingToSave()
    {
        var writing = await ANewEntry();

        writing.Tags = "chemistry";

        Assert.False(writing.CanSave);
    }

    [Fact]
    public async Task KeepTheNewEntryInTheStore()
    {
        var writing = await ANewEntry();
        writing.Title = "Q";
        writing.Body = "A";
        writing.Tags = "#chemistry, exam-january";

        await writing.SaveAsync();

        var kept = Assert.Single(await _store.GetAllAsync());
        Assert.Equal("Q", kept.Title);
        Assert.Equal("A", kept.Body);
        Assert.Equal([new Tag("chemistry"), new Tag("exam-january")], kept.Tags);
    }

    [Fact]
    public async Task DateTheNewEntryByTheLocalDay()
    {
        var writing = await ANewEntry();
        writing.Title = "Q";

        await writing.SaveAsync();

        var entry = Assert.Single(await _store.GetAllAsync());
        Assert.Equal(new DateOnly(2026, 10, 9), entry.CreatedOn);
        Assert.Equal(Now, entry.CreatedAt);
        Assert.Equal(TimeSpan.FromHours(2), entry.CreatedAt.Offset);
    }

    [Fact]
    public async Task CloseEmptyOnceTheEntryIsSaved()
    {
        var diary = await ADiary();
        var writing = ANewEntryIn(diary);
        writing.Title = "Q";
        writing.Body = "A";
        writing.Tags = "chemistry";

        await writing.SaveAsync();

        Assert.Null(diary.Writing);
        Assert.Equal(("", "", ""), (writing.Title, writing.Body, writing.Tags));
    }

    [Fact]
    public async Task KeepTheWordsForTheNextTimeWhenCancelled()
    {
        var diary = await ADiary();
        var writing = ANewEntryIn(diary);
        writing.Title = "Q";
        writing.Body = "Half a thought";
        writing.Tags = "chemistry";

        writing.Cancel();
        Assert.Null(diary.Writing);
        Assert.Empty(_store.Calls);

        var again = ANewEntryIn(diary);
        Assert.Equal(("Q", "Half a thought", "chemistry"), (again.Title, again.Body, again.Tags));
    }

    // Made the way the app makes one: by the diary.
    private Task<DiaryViewModel> ADiary() =>
        DiaryViewModel.LoadAsync(
            _store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());

    private async Task<NewEntryViewModel> ANewEntry() => ANewEntryIn(await ADiary());

    private static NewEntryViewModel ANewEntryIn(DiaryViewModel diary)
    {
        diary.StartNewEntry();
        return Assert.IsType<NewEntryViewModel>(diary.Writing);
    }
}
