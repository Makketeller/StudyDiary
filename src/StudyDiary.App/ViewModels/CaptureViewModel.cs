// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.ObjectModel;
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
    private readonly IScreenshots _screenshots;
    private readonly TimeProvider _clock;
    private readonly Action _closed;

    private string? _problem;
    private bool _isBusy;
    private bool _mayLoseWords;
    private bool _isTakingScreenshot;
    private bool _showsShortcut;

    /// <param name="unfinished">What the last window was closed on, or empty.</param>
    /// <param name="closed">Closes the window.</param>
    internal CaptureViewModel(
        ICaptures captures, IFilePicker files, IScreenshots screenshots, ICaptureShortcut shortcut,
        TimeProvider clock, string unfinished, Action closed)
        : base(captures.Attachments, files, title: "", body: WordsIn(unfinished), tags: "",
            SourcePickerViewModel.Empty(), new SymbolsViewModel())
    {
        _captures = captures;
        _screenshots = screenshots;
        _clock = clock;
        _closed = closed;
        Pictures = [.. LinesOf(unfinished).Where(AttachmentName.IsReference).Select(APicture)];
        Pictures.CollectionChanged += (_, _) => OnPicturesChanged();
        Shortcut = new CaptureShortcutViewModel(shortcut, finished: () => ShowsShortcut = false);
    }

    /// <summary>The keys that open this window from any program.</summary>
    public CaptureShortcutViewModel Shortcut { get; }

    /// <summary>True while the keys are being changed, in place of the thought.</summary>
    public bool ShowsShortcut
    {
        get => _showsShortcut;
        private set => SetField(ref _showsShortcut, value);
    }

    public void ShowShortcut() => ShowsShortcut = true;

    // Pictures. A line that names a file means nothing to someone who only
    // wants to keep a thought, so here they are beside the words, and become
    // lines of the entry when it is saved.

    public ObservableCollection<CapturedPicture> Pictures { get; }

    public bool HasPictures => Pictures.Count > 0;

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
                await AddImagesAsync([screenshot]);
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

    /// <summary>Keeps the images beside the words: there is never anything to write.</summary>
    public override async Task<string?> AddImagesAsync(IReadOnlyList<NewImage> images)
    {
        if (await base.AddImagesAsync(images) is { } references)
        {
            foreach (var reference in LinesOf(references))
                Pictures.Add(APicture(reference));
        }

        return null;
    }

    private protected override string WholeBody =>
        string.Join("\n\n", new[] { Body, string.Join('\n', Pictures.Select(picture => picture.Reference)) }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    private static string[] LinesOf(string text) => text.Split('\n');

    private static string WordsIn(string unfinished) =>
        string.Join('\n', LinesOf(unfinished).Where(line => !AttachmentName.IsReference(line))).Trim();

    private CapturedPicture APicture(string reference) =>
        new(reference, removed: picture => Pictures.Remove(picture));

    private void OnPicturesChanged()
    {
        _mayLoseWords = false;
        OnPropertyChanged(nameof(HasPictures));
        OnPropertyChanged(nameof(CanSave));
    }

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
    public bool CanClose => !_isBusy && (_mayLoseWords || Entry.IsBlank(Title, WholeBody));

    public override Task SaveAsync()
    {
        if (!CanSave)
            return Task.CompletedTask;

        var now = _clock.GetLocalNow();
        var entry = Entry.Create(Title, WholeBody, DateOnly.FromDateTime(now.DateTime), now);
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
            () => _captures.KeepUnfinishedAsync(WholeBody),
            problem: "These words couldn't be kept for later. Closing again lets them go.");
        _mayLoseWords = Problem is not null;
    }

    private protected override void OnBodyChanged() => _mayLoseWords = false;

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
            Pictures.Clear();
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
