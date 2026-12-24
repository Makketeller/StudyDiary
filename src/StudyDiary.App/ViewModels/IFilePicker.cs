// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The system's own windows for choosing files and folders. An interface, so
/// view models stay free of Avalonia and tests can answer for the user
/// (ARCHITECTURE). Each choice is a full path, or null when cancelled.
/// </summary>
public interface IFilePicker
{
    Task<string?> ChooseFolderAsync(string title);

    Task<string?> ChooseBackupAsync();

    /// <summary>The images chosen, or none when cancelled.</summary>
    Task<IReadOnlyList<NewImage>> ChooseImagesAsync();

    Task<PickedPdf?> ChoosePdfAsync();

    Task<string?> ChooseWhereToSaveBackupAsync(string suggestedName);

    /// <summary>
    /// Opens a folder in the system's file manager. False when it would not.
    /// </summary>
    Task<bool> OpenFolderAsync(string folder);

    /// <summary>
    /// Opens a file in the system's own program for it. False when it would
    /// not.
    /// </summary>
    Task<bool> OpenFileAsync(string file);
}
