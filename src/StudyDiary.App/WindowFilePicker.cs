// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Platform.Storage;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// The system's file and folder windows, opened from the app's own window.
/// </summary>
internal sealed class WindowFilePicker(Window window) : IFilePicker
{
    private static readonly FilePickerFileType BackupType = new("StudyDiary backup")
    {
        Patterns = ["*.zip"],
        MimeTypes = ["application/zip"],
        AppleUniformTypeIdentifiers = ["public.zip-archive"],
    };

    public async Task<string?> ChooseFolderAsync(string title)
    {
        var folders = await window.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions { Title = title, AllowMultiple = false });

        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }

    public async Task<string?> ChooseBackupAsync()
    {
        var files = await window.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Choose a backup",
                AllowMultiple = false,
                FileTypeFilter = [BackupType],
            });

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    public async Task<string?> ChooseWhereToSaveBackupAsync(string suggestedName)
    {
        var file = await window.StorageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = "Back up your diary",
                SuggestedFileName = suggestedName,
                DefaultExtension = "zip",
                FileTypeChoices = [BackupType],
                ShowOverwritePrompt = true,
            });

        return file?.TryGetLocalPath();
    }

    public Task<bool> OpenFolderAsync(string folder) =>
        window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(folder));
}
