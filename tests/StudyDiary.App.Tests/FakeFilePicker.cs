// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>
/// A user who always chooses <see cref="Choice"/>, or cancels when it is null.
/// </summary>
internal sealed class FakeFilePicker : IFilePicker
{
    public string? Choice { get; set; }

    public bool CanOpenFolders { get; set; } = true;

    public string? SuggestedName { get; private set; }

    public Task<string?> ChooseFolderAsync(string title) => Task.FromResult(Choice);

    /// <summary>The images the user picks.</summary>
    public List<NewImage> Images { get; } = [];

    public Task<IReadOnlyList<NewImage>> ChooseImagesAsync() =>
        Task.FromResult<IReadOnlyList<NewImage>>([.. Images]);

    /// <summary>The PDF the user picks, or null for none.</summary>
    public PickedPdf? Pdf { get; set; }

    public bool CanOpenFiles { get; set; } = true;

    public string? OpenedFile { get; private set; }

    public Task<PickedPdf?> ChoosePdfAsync() => Task.FromResult(Pdf);

    public Task<bool> OpenFileAsync(string file)
    {
        OpenedFile = file;
        return Task.FromResult(CanOpenFiles);
    }

    public Task<string?> ChooseBackupAsync() => Task.FromResult(Choice);

    public Task<string?> ChooseWhereToSaveBackupAsync(string suggestedName)
    {
        SuggestedName = suggestedName;
        return Task.FromResult(Choice);
    }

    public Task<bool> OpenFolderAsync(string folder) => Task.FromResult(CanOpenFolders);
}
