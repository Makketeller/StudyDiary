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
/// One of the two things quick capture writes: an entry, or a post in the daily
/// log. Saving and closing are the window's, <see cref="CaptureViewModel"/>.
/// </summary>
public sealed class CaptureSheetViewModel : WritingViewModel
{
    private readonly Action _changed;
    private readonly Func<Task> _save;
    private readonly Action _cancel;

    /// <param name="body">Its text as it was kept, pictures included.</param>
    /// <param name="logDay">The day of a post in the daily log, or null for an entry.</param>
    /// <param name="changed">Told when the text or the pictures change.</param>
    internal CaptureSheetViewModel(
        IAttachments attachments, IFilePicker files, IScreenshots screenshots, string title, string tags, string body, DateOnly? logDay,
        Action changed, Func<Task> save, Action cancel)
        : base(attachments, files, title, WordsIn(body), tags, SourcePickerViewModel.Empty(), new WritingPanels(screenshots))
    {
        LogDay = logDay is { } day ? TimeText.Day(day) : null;
        _changed = changed;
        _save = save;
        _cancel = cancel;
        Pictures = [.. LinesOf(body).Where(AttachmentName.IsReference).Select(APicture)];
        Pictures.CollectionChanged += (_, _) => OnPicturesChanged();
    }

    public override string? LogDay { get; }

    public override string BodyHint => LogDay is null ? "Answer, or just a thought" : base.BodyHint;

    // Pictures. A line that names a file means nothing to someone who only
    // wants to keep a thought, so here they are beside the words, and become
    // lines of the text when it is saved.

    public ObservableCollection<CapturedPicture> Pictures { get; }

    public bool HasPictures => Pictures.Count > 0;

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

    /// <summary>True when closing the window would lose something.</summary>
    internal bool HasWords => !Entry.IsBlank(Title, WholeBody) || !string.IsNullOrWhiteSpace(Tags);

    internal void Clear()
    {
        Title = "";
        Tags = "";
        Body = "";
        Pictures.Clear();
        Problem = null;
    }

    public override Task SaveAsync() => _save();

    public override void Cancel() => _cancel();

    internal override string WholeBody =>
        string.Join("\n\n", new[] { Body, string.Join('\n', Pictures.Select(picture => picture.Reference)) }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    private protected override void OnBodyChanged() => _changed();

    private static string[] LinesOf(string text) => text.Split('\n');

    private static string WordsIn(string body) =>
        string.Join('\n', LinesOf(body).Where(line => !AttachmentName.IsReference(line))).Trim();

    private CapturedPicture APicture(string reference) =>
        new(reference, removed: picture => Pictures.Remove(picture));

    private void OnPicturesChanged()
    {
        _changed();
        OnPropertyChanged(nameof(HasPictures));
        OnPropertyChanged(nameof(CanSave));
    }
}
