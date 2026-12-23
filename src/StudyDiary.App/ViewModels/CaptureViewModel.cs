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
/// Quick capture (DESIGN §9): one thought, written in a window of its own while
/// the diary may be closed, or open elsewhere. It is left for the diary to take
/// in, and has no question, tags or source until it is edited there.
/// </summary>
public sealed class CaptureViewModel : WritingViewModel
{
    private readonly ICaptures _captures;
    private readonly TimeProvider _clock;
    private readonly Action _closed;

    private string? _problem;
    private bool _isBusy;
    private bool _mayLoseWords;

    /// <param name="unfinished">What the last window was closed on, or empty.</param>
    /// <param name="closed">Closes the window.</param>
    internal CaptureViewModel(
        ICaptures captures, IFilePicker files, TimeProvider clock, string unfinished, Action closed)
        : base(captures.Attachments, files, title: "", body: unfinished, tags: "",
            SourcePickerViewModel.Empty(), new SymbolsViewModel())
    {
        _captures = captures;
        _clock = clock;
        _closed = closed;
    }

    /// <summary>Why the words could not be kept, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    /// <summary>
    /// The images in the text, so that a pasted screenshot is seen to have
    /// arrived, or null.
    /// </summary>
    public string? Images => AttachmentName.In(Body) is { Count: > 0 } names
        ? string.Join('\n', names.Select(name => Formatting.ImageReference("", name)))
        : null;

    /// <summary>
    /// False while closing the window would lose words. <see cref="CancelAsync"/>
    /// keeps them, and closes it.
    /// </summary>
    public bool CanClose => !_isBusy && (_mayLoseWords || Entry.IsBlank(Title, Body));

    public override Task SaveAsync()
    {
        if (!CanSave)
            return Task.CompletedTask;

        var now = _clock.GetLocalNow();
        var entry = Entry.Create(Title, Body, DateOnly.FromDateTime(now.DateTime), now);
        return KeepAndCloseAsync(
            () => _captures.KeepAsync(entry),
            problem: "This couldn't be saved.");
    }

    // Bound to the Cancel button and the Escape key: it only awaits (ARCHITECTURE).
    public override async void Cancel() => await CancelAsync();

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
            () => _captures.KeepUnfinishedAsync(Body),
            problem: "These words couldn't be kept for later. Closing again lets them go.");
        _mayLoseWords = Problem is not null;
    }

    private protected override void OnBodyChanged()
    {
        _mayLoseWords = false;
        OnPropertyChanged(nameof(Images));
    }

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
            Body = "";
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
