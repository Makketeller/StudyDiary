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

public class TaggingViewModelShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 0, 30, 0, TimeSpan.FromHours(1));

    private readonly Entry _entry = Entry.Create(
        "Q", "A", new DateOnly(2026, 10, 9),
        new DateTimeOffset(2026, 10, 9, 9, 0, 0, TimeSpan.Zero));
    private readonly InMemoryEntryStore _store;

    public TaggingViewModelShould()
    {
        _entry.SetTags([new Tag("chemistry"), new Tag("exam-january")]);
        _store = new InMemoryEntryStore([_entry]);
    }

    // The space at the end keeps the next word typed out of the last tag.
    [Fact]
    public async Task StartFromTheEntrysOwnTagsWithRoomForAnother() =>
        Assert.Equal("chemistry exam-january ", (await ATagging()).Tags);

    [Fact]
    public async Task StartEmptyForAnEntryWithoutTags()
    {
        _entry.SetTags([]);

        Assert.Equal("", (await ATagging()).Tags);
    }

    [Fact]
    public async Task LeaveTheEntryAloneUntilItIsSaved()
    {
        var tagging = await ATagging();

        tagging.Tags = "german";

        Assert.Equal(new[] { "chemistry", "exam-january" }, NamesOf(_entry));
    }

    [Theory]
    [InlineData("german physics")]
    [InlineData("german, physics")]
    [InlineData("german,physics")]
    [InlineData("#german #physics")]
    [InlineData("  german \t physics  ")]
    [InlineData("# german , , ##physics #")]
    [InlineData("german physics German")]
    public async Task ReadTagsHoweverTheyAreTyped(string typed)
    {
        var tagging = await ATagging();
        tagging.Tags = typed;

        await tagging.SaveAsync();

        Assert.Equal(new[] { "german", "physics" }, NamesOf(_entry));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ,  ")]
    [InlineData("#")]
    public async Task RemoveEveryTagWhenNoneIsLeft(string typed)
    {
        var tagging = await ATagging();
        tagging.Tags = typed;

        await tagging.SaveAsync();

        Assert.Empty(_entry.Tags);
    }

    [Fact]
    public async Task KeepTheNewTagsInTheStore()
    {
        var tagging = await ATagging();
        tagging.Tags = "german";

        await tagging.SaveAsync();

        Assert.Equal(new[] { "german" }, NamesOf(Assert.Single(await _store.GetAllAsync())));
        Assert.Equal(nameof(InMemoryEntryStore.UpdateAsync), Assert.Single(_store.Calls));
    }

    // Tags compare without capitals, so this change is easy to miss.
    [Fact]
    public async Task SaveAChangeOfCapitals()
    {
        var tagging = await ATagging();
        tagging.Tags = "Chemistry exam-january";

        await tagging.SaveAsync();

        Assert.Equal(new[] { "Chemistry", "exam-january" }, NamesOf(_entry));
        Assert.Single(_store.Calls);
    }

    [Fact]
    public async Task SaveNothingWhenNoTagChanged()
    {
        var tagging = await ATagging();
        tagging.Tags = "#chemistry, #exam-january";

        await tagging.SaveAsync();

        Assert.Empty(_store.Calls);
    }

    [Fact]
    public async Task ChangeNothingWhenCancelled()
    {
        var tagging = await ATagging();
        tagging.Tags = "german";

        tagging.Cancel();

        Assert.Equal(new[] { "chemistry", "exam-january" }, NamesOf(_entry));
        Assert.Empty(_store.Calls);
    }

    private static IEnumerable<string> NamesOf(Entry entry) => entry.Tags.Select(tag => tag.Name);

    // Made the way the app makes one: by the diary, for its selected entry.
    private async Task<TaggingViewModel> ATagging()
    {
        var diary = await DiaryViewModel.LoadAsync(
            _store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());
        diary.SelectedEntry = _entry;
        diary.StartTagging();

        return Assert.IsType<TaggingViewModel>(diary.Tagging);
    }
}
