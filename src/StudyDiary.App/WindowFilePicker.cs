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

    // Every kind the app shows (IAttachments).
    private static readonly FilePickerFileType ImageType = new("Images")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.gif", "*.webp", "*.bmp"],
        MimeTypes = ["image/png", "image/jpeg", "image/gif", "image/webp", "image/bmp"],
        AppleUniformTypeIdentifiers = ["public.image"],
    };

    private static readonly FilePickerFileType PdfType = new("PDF")
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
        AppleUniformTypeIdentifiers = ["com.adobe.pdf"],
    };

    /// <summary>A file from a window of the system's, or from its clipboard.</summary>
    public static NewImage ToNewImage(IStorageFile file) => new(file.Name, file.OpenReadAsync);

    public async Task<IReadOnlyList<NewImage>> ChooseImagesAsync()
    {
        var files = await ThatExistAsync(window.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Choose images",
                AllowMultiple = true,
                FileTypeFilter = [ImageType],
            }));

        return [.. files.Select(ToNewImage)];
    }

    public async Task<PickedPdf?> ChoosePdfAsync()
    {
        var files = await ThatExistAsync(window.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Choose a PDF",
                AllowMultiple = false,
                FileTypeFilter = [PdfType],
            }));

        return files.Count == 0 ? null : new PickedPdf(files[0].Name, files[0].OpenReadAsync);
    }

    public async Task<string?> ChooseFolderAsync(string title)
    {
        var folders = await ThatExistAsync(window.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions { Title = title, AllowMultiple = false }));

        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }

    public async Task<string?> ChooseBackupAsync()
    {
        var files = await ThatExistAsync(window.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Choose a backup",
                AllowMultiple = false,
                FileTypeFilter = [BackupType],
            }));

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

    public Task<bool> OpenFileAsync(string file) =>
        window.Launcher.LaunchFileInfoAsync(new FileInfo(file));

    // GTK's window lets a name be typed that isn't there, and Avalonia throws on it.
    // Nothing was chosen then, as with Cancel.
    private static async Task<IReadOnlyList<T>> ThatExistAsync<T>(Task<IReadOnlyList<T>> choosing)
        where T : IStorageItem
    {
        try
        {
            return await choosing;
        }
        catch (ArgumentException)
        {
            return [];
        }
    }
}
