// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.Data.Tests;

/// <summary>Taking back the latest review (DESIGN §4, §7).</summary>
public class JsonEntryStoreUndoShould : IDisposable
{
    private static readonly ReviewRecord Older =
        new(new DateOnly(2026, 12, 20), ReviewOutcome.Pass, 2, 3, IsPractice: false);
    private static readonly ReviewRecord Latest =
        new(new DateOnly(2026, 12, 22), ReviewOutcome.Fail, 3, 1, IsPractice: false);

    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    [Fact]
    public async Task PutTheBoxBackAndRemoveOnlyTheLatestReview()
    {
        var (store, entry, before) = await AFailedEntryAsync();

        entry.ApplyReview(before);
        await store.UndoReviewAsync(entry, Latest);

        var dto = await EntryOnDiskAsync();
        Assert.Equal(before, new ReviewState(dto.ReviewState.Box, dto.ReviewState.EnteredOn));
        Assert.Equal(Older, EntryMapping.ToReviewRecord(Assert.Single(dto.ReviewHistory)));
    }

    [Fact]
    public async Task CountTheReviewsThatStandAndNoPractice()
    {
        var (store, entry, before) = await AFailedEntryAsync();
        Assert.Equal(2, await store.CountReviewsAsync());

        entry.ApplyReview(before);
        await store.UndoReviewAsync(entry, Latest);
        await store.AppendReviewAsync(entry.Id, Older with { BoxBefore = 3, IsPractice = true });

        Assert.Equal(1, await store.CountReviewsAsync());
    }

    [Fact]
    public async Task RefuseToUndoAReviewThatIsNotTheLatest()
    {
        var (store, entry, before) = await AFailedEntryAsync();

        entry.ApplyReview(before);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.UndoReviewAsync(entry, Older));

        var dto = await EntryOnDiskAsync();
        Assert.Equal(1, dto.ReviewState.Box);
        Assert.Equal(2, dto.ReviewHistory.Count);
    }

    [Fact]
    public async Task RefuseToUndoTheSameReviewTwice()
    {
        var (store, entry, before) = await AFailedEntryAsync();
        entry.ApplyReview(before);
        await store.UndoReviewAsync(entry, Latest);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.UndoReviewAsync(entry, Latest));

        Assert.Single((await EntryOnDiskAsync()).ReviewHistory);
    }

    [Fact]
    public async Task RefuseToUndoAReviewOfAnEntryItDoesNotHold()
    {
        var store = await _profile.CreateAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => store.UndoReviewAsync(TestProfile.AnEntry(), Latest));
    }

    // The keyboard is faster than the disk.
    [Fact]
    public async Task UndoAReviewThatIsStillBeingSaved()
    {
        var (store, entry, before) = await AFailedEntryAsync();
        var pass = Latest with { Outcome = ReviewOutcome.Pass, BoxAfter = 4 };

        var answering = store.AppendReviewAsync(entry.Id, pass);
        entry.ApplyReview(before);
        var undoing = store.UndoReviewAsync(entry, pass);
        await Task.WhenAll(answering, undoing);

        Assert.Equal(2, (await EntryOnDiskAsync()).ReviewHistory.Count);
    }

    // An answer or an undo changes the entry while an earlier save still runs.
    [Fact]
    public async Task SaveAnUndoAsItWasAskedForWhenItWaitsForTheDisk()
    {
        var (store, entry, before) = await AFailedEntryAsync();
        using var diskIsFree = new ManualResetEventSlim();
        DiskSteps.BeforeEachStep.Value = (_, _) => diskIsFree.Wait(TimeSpan.FromSeconds(10));
        var waiting = store.AddAsync(TestProfile.AnEntry("Another"));

        entry.ApplyReview(before);
        var undoing = store.UndoReviewAsync(entry, Latest);
        entry.ApplyReview(new ReviewState(4, Latest.ReviewedOn));
        diskIsFree.Set();
        await Task.WhenAll(waiting, undoing);

        var (_, payload) = await JsonEntryStore.ReadAndCheckAsync(
            _profile.HeaderPath, _profile.PayloadPath);
        var dto = payload.Entries.Single(held => held.Id == entry.Id);
        Assert.Equal((before.Box, 1), (dto.ReviewState.Box, dto.ReviewHistory.Count));
    }

    [Fact]
    public async Task SaveAnAnswerAsItWasGivenWhenItWaitsForTheDisk()
    {
        var (store, entry, _) = await AFailedEntryAsync();
        var pass = new ReviewRecord(Latest.ReviewedOn, ReviewOutcome.Pass, 1, 2, IsPractice: false);
        var failed = entry.ReviewState;
        using var diskIsFree = new ManualResetEventSlim();
        DiskSteps.BeforeEachStep.Value = (_, _) => diskIsFree.Wait(TimeSpan.FromSeconds(10));
        var waiting = store.AddAsync(TestProfile.AnEntry("Another"));

        entry.ApplyReview(new ReviewState(2, pass.ReviewedOn));
        var answering = store.RecordReviewAsync(entry, pass);
        entry.ApplyReview(failed);
        diskIsFree.Set();
        await Task.WhenAll(waiting, answering);

        var (_, payload) = await JsonEntryStore.ReadAndCheckAsync(
            _profile.HeaderPath, _profile.PayloadPath);
        var dto = payload.Entries.Single(held => held.Id == entry.Id);
        Assert.Equal((2, 3), (dto.ReviewState.Box, dto.ReviewHistory.Count));
    }

    // In box 3 after one review, then failed.
    private async Task<(IProfileStore Store, Entry Entry, ReviewState Before)> AFailedEntryAsync()
    {
        var store = await _profile.CreateAsync();
        var entry = TestProfile.AnEntry();
        var before = entry.ReviewState;
        await store.AddAsync(entry);
        await store.AppendReviewAsync(entry.Id, Older);
        await store.AppendReviewAsync(entry.Id, Latest);
        entry.ApplyReview(new ReviewState(1, Latest.ReviewedOn));
        await store.UpdateAsync(entry);

        return (store, entry, before);
    }

    private async Task<EntryDto> EntryOnDiskAsync()
    {
        var (_, payload) = await JsonEntryStore.ReadAndCheckAsync(
            _profile.HeaderPath, _profile.PayloadPath);
        return Assert.Single(payload.Entries);
    }
}
