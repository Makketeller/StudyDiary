// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.Tests;

/// <summary>
/// A store that keeps its entries and log in lists, so App's tests reach no disk
/// (ARCHITECTURE). Logs each saving call, so a test can check the order.
/// </summary>
internal sealed class InMemoryEntryStore(
    IEnumerable<Entry> entries, IEnumerable<DayLog>? log = null, IEnumerable<Paper>? papers = null)
    : IDiaryStore
{
    private readonly List<Entry> _entries = [.. entries];
    private readonly List<DayLog> _log = [.. log ?? []];
    private readonly List<Paper> _papers = [.. papers ?? []];
    private readonly Dictionary<Guid, List<ReviewRecord>> _history = new();

    /// <summary>The saving calls made so far, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>What every save of words meets, like a full disk, or null when they work.</summary>
    public Exception? Trouble { get; set; }

    /// <summary>What a save of words waits for, or null.</summary>
    public Task? Until { get; set; }

    private async Task MeetTroubleAsync()
    {
        if (Until is not null)
            await Until;
        if (Trouble is not null)
            throw Trouble;
    }

    public IReadOnlyList<ReviewRecord> HistoryOf(Guid entryId) =>
        _history.TryGetValue(entryId, out var records) ? records : [];

    public Task<IReadOnlyList<Entry>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<Entry>>([.. _entries]);

    public FakeAttachments Attachments { get; } = new();

    IAttachments IEntryStore.Attachments => Attachments;

    public async Task AddAsync(Entry entry)
    {
        await MeetTroubleAsync();
        if (_entries.Exists(held => held.Id == entry.Id))
            throw new InvalidOperationException($"Entry {entry.Id} is already held.");

        _entries.Add(entry);
        Calls.Add(nameof(AddAsync));
    }

    public async Task UpdateAsync(Entry entry)
    {
        await MeetTroubleAsync();
        var index = _entries.FindIndex(held => held.Id == entry.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Entry {entry.Id} is not held.");

        _entries[index] = entry;
        Calls.Add(nameof(UpdateAsync));
    }

    public Task DeleteAsync(Guid id)
    {
        if (_entries.RemoveAll(held => held.Id == id) == 0)
            throw new KeyNotFoundException($"Entry {id} is not held.");

        _history.Remove(id);
        Calls.Add(nameof(DeleteAsync));
        return Task.CompletedTask;
    }

    public Task RecordReviewAsync(Entry entry, ReviewRecord record)
    {
        var index = _entries.FindIndex(held => held.Id == entry.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Entry {entry.Id} is not held.");

        _entries[index] = entry;
        AddToHistory(entry.Id, record);
        Calls.Add(nameof(RecordReviewAsync));
        return Task.CompletedTask;
    }

    public Task AppendReviewAsync(Guid entryId, ReviewRecord record)
    {
        if (!_entries.Exists(held => held.Id == entryId))
            throw new KeyNotFoundException($"Entry {entryId} is not held.");

        AddToHistory(entryId, record);
        Calls.Add(nameof(AppendReviewAsync));
        return Task.CompletedTask;
    }

    private void AddToHistory(Guid entryId, ReviewRecord record)
    {
        if (!_history.TryGetValue(entryId, out var records))
        {
            records = new List<ReviewRecord>();
            _history[entryId] = records;
        }

        records.Add(record);
    }

    public Task UndoReviewAsync(Entry entry, ReviewRecord record)
    {
        var index = _entries.FindIndex(held => held.Id == entry.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Entry {entry.Id} is not held.");

        if (HistoryOf(entry.Id).LastOrDefault() != record)
            throw new InvalidOperationException("The review to undo is not the latest.");

        _entries[index] = entry;
        _history[entry.Id].RemoveAt(_history[entry.Id].Count - 1);
        Calls.Add(nameof(UndoReviewAsync));
        return Task.CompletedTask;
    }

    public Task<int> CountReviewsAsync() => Task.FromResult(
        _history.Values.Sum(records => records.Count(record => !record.IsPractice)));

    public Task<IReadOnlyList<DayLog>> GetDayLogsAsync() =>
        Task.FromResult<IReadOnlyList<DayLog>>([.. _log]);

    public async Task AddDayLogAsync(DayLog post)
    {
        await MeetTroubleAsync();
        if (_log.Exists(held => held.Id == post.Id))
            throw new InvalidOperationException($"Log post {post.Id} is already held.");

        _log.Add(post);
        Calls.Add(nameof(AddDayLogAsync));
    }

    public async Task UpdateDayLogAsync(DayLog post)
    {
        await MeetTroubleAsync();
        var index = _log.FindIndex(held => held.Id == post.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Log post {post.Id} is not held.");

        _log[index] = post;
        Calls.Add(nameof(UpdateDayLogAsync));
    }

    public Task DeleteDayLogAsync(Guid id)
    {
        if (_log.RemoveAll(held => held.Id == id) == 0)
            throw new KeyNotFoundException($"Log post {id} is not held.");

        Calls.Add(nameof(DeleteDayLogAsync));
        return Task.CompletedTask;
    }

    public FakePaperFiles PaperFiles { get; } = new();

    IPaperFiles IPaperStore.PaperFiles => PaperFiles;

    public FakePaperTexts PaperTexts { get; } = new();

    IPaperTexts IPaperStore.PaperTexts => PaperTexts;

    public Task<IReadOnlyList<Paper>> GetPapersAsync() =>
        Task.FromResult<IReadOnlyList<Paper>>([.. _papers]);

    public async Task AddPaperAsync(Paper paper)
    {
        await MeetTroubleAsync();
        if (_papers.Exists(held => held.Id == paper.Id))
            throw new InvalidOperationException($"Paper {paper.Id} is already held.");

        _papers.Add(paper);
        Calls.Add(nameof(AddPaperAsync));
    }

    public async Task UpdatePaperAsync(Paper paper)
    {
        await MeetTroubleAsync();
        var index = _papers.FindIndex(held => held.Id == paper.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Paper {paper.Id} is not held.");

        _papers[index] = paper;
        Calls.Add(nameof(UpdatePaperAsync));
    }

    public Task DeletePaperAsync(Guid id, IReadOnlyList<Entry> writtenFromIt)
    {
        if (_papers.RemoveAll(held => held.Id == id) == 0)
            throw new KeyNotFoundException($"Paper {id} is not held.");

        foreach (var entry in writtenFromIt)
            _entries[_entries.FindIndex(held => held.Id == entry.Id)] = entry;
        Calls.Add(nameof(DeletePaperAsync));
        return Task.CompletedTask;
    }
}
