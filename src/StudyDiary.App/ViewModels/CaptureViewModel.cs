// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Quick capture (DESIGN §9): an entry or a post in the daily log, written in a
/// window of its own while the diary may be closed, or open elsewhere. It is
/// left for the diary to take in.
/// </summary>
public sealed class CaptureViewModel : ViewModelBase
{
    private readonly ICaptures _captures;
    private readonly IScreenshots _screenshots;
    private readonly TimeProvider _clock;
    private readonly Action _closed;
    private readonly DateOnly _openedOn;

    private bool _isLogPost;
    private string? _problem;
    private bool _isBusy;
    private bool _mayLoseWords;
    private bool _isTakingScreenshot;
    private bool _showsShortcut;

    /// <param name="unfinished">What the last window was closed on.</param>
    /// <param name="closed">Closes the window.</param>
    internal CaptureViewModel(
        ICaptures captures, IFilePicker files, IScreenshots screenshots, ICaptureShortcut shortcut,
        TimeProvider clock, UnfinishedCapture unfinished, Action closed)
    {
        _captures = captures;
        _screenshots = screenshots;
        _clock = clock;
        _closed = closed;
        // As in the diary: what is begun before midnight is about that day.
        _openedOn = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        Entry = ASheet(unfinished.Title, unfinished.Tags, unfinished.Body, logDay: null);
        LogPost = ASheet("", "", unfinished.LogBody, _openedOn);
        _isLogPost = LogPost.HasWords && !Entry.HasWords;
        Shortcut = new CaptureShortcutViewModel(shortcut, finished: () => ShowsShortcut = false);

        CaptureSheetViewModel ASheet(string title, string tags, string body, DateOnly? logDay) => new(
            captures.Attachments, files, title, tags, body, logDay,
            changed: () => _mayLoseWords = false, save: SaveAsync, cancel: Cancel);
    }

    // The two sheets. Each keeps its own words, so that a look at the other
    // one moves nothing.

    public CaptureSheetViewModel Entry { get; }

    public CaptureSheetViewModel LogPost { get; }

    public bool IsLogPost
    {
        get => _isLogPost;
        private set
        {
            if (!SetField(ref _isLogPost, value))
                return;

            Problem = null;
            OnPropertyChanged(nameof(Sheet));
        }
    }

    /// <summary>The one on screen, which is the one that is saved.</summary>
    public CaptureSheetViewModel Sheet => IsLogPost ? LogPost : Entry;

    public void ShowEntry() => IsLogPost = false;

    public void ShowLogPost() => IsLogPost = true;

    public void ShowOther() => IsLogPost = !IsLogPost;

    // The keys that open this window from any program

    public CaptureShortcutViewModel Shortcut { get; }

    /// <summary>True while the keys are being changed, in place of the sheet.</summary>
    public bool ShowsShortcut
    {
        get => _showsShortcut;
        private set => SetField(ref _showsShortcut, value);
    }

    public void ShowShortcut() => ShowsShortcut = true;

    /// <summary>Has the user take a picture of the screen, and keeps it.</summary>
    public async Task AddScreenshotAsync()
    {
        // The window is out of the way meanwhile, but a double click is fast.
        if (_isTakingScreenshot)
            return;

        _isTakingScreenshot = true;
        Problem = null;
        try
        {
            if (await _screenshots.TakeAsync() is { } screenshot)
                await Sheet.AddImagesAsync([screenshot]);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = "StudyDiary can't take a screenshot here. Take one with your computer's own "
                + "screenshot key, and paste it with Ctrl+V.";
        }
        finally
        {
            _isTakingScreenshot = false;
        }
    }

    // Saving and closing

    /// <summary>Why the words could not be kept or no screenshot be taken, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    /// <summary>
    /// False while closing the window would lose words. <see cref="CancelAsync"/>
    /// keeps them, and closes it.
    /// </summary>
    public bool CanClose => !_isBusy && (_mayLoseWords || !HasWords);

    private bool HasWords => Entry.HasWords || LogPost.HasWords;

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    /// <summary>
    /// Keeps what is on the sheet for the diary, and closes the window. Words
    /// on the other sheet are there the next time.
    /// </summary>
    public Task SaveAsync()
    {
        if (!Sheet.CanSave)
            return Task.CompletedTask;

        var keep = IsLogPost ? KeepPost() : KeepEntry();
        return KeepAndCloseAsync(
            async () =>
            {
                await keep();
                // At once, so that it is not kept twice if what follows fails.
                Sheet.Clear();
                if (HasWords)
                    await KeepUnfinishedAsync();
            },
            problem: "This couldn't be saved.");
    }

    // Bound to the Cancel button and the Escape key: it only awaits (ARCHITECTURE).
    public async void Cancel() => await CancelAsync();

    /// <summary>
    /// Closes the window. The words are there the next time, as a cancelled
    /// entry's are in the diary.
    /// </summary>
    public async Task CancelAsync()
    {
        if (CanClose)
        {
            _closed();
            return;
        }

        // The second time it closes all the same: a full disk must not leave a
        // window that can't be got rid of.
        await KeepAndCloseAsync(
            KeepUnfinishedAsync,
            problem: "These words couldn't be kept for later. Closing again lets them go.");
        _mayLoseWords = Problem is not null;
    }

    private Func<Task> KeepEntry()
    {
        var now = _clock.GetLocalNow();
        var entry = Domain.Entries.Entry.Create(
            Entry.Title, Entry.WholeBody, DateOnly.FromDateTime(now.DateTime), now);
        entry.SetTags(TagText.Read(Entry.Tags));
        return () => _captures.KeepAsync(entry);
    }

    private Func<Task> KeepPost()
    {
        var post = DayLog.Create(LogPost.WholeBody, _openedOn, _clock.GetLocalNow());
        return () => _captures.KeepAsync(post);
    }

    private Task KeepUnfinishedAsync() => _captures.KeepUnfinishedAsync(
        new UnfinishedCapture(Entry.Title, Entry.Tags, Entry.WholeBody, LogPost.WholeBody));

    // Once at a time: a double click must not keep the same thought twice.
    private async Task KeepAndCloseAsync(Func<Task> keep, string problem)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            await keep();
            Problem = null;
            Entry.Clear();
            LogPost.Clear();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"{problem} {e.Message}";
            return;
        }
        finally
        {
            _isBusy = false;
        }

        _closed();
    }
}
