// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Lets images be pasted and dropped into a text box that belongs to a
/// <see cref="WritingViewModel"/>, which keeps them.
/// </summary>
internal sealed class ImagePasting
{
    // An image on the clipboard has no name of its own.
    private const string PastedImageLabel = "Pasted image";

    private readonly TextBox _box;
    private readonly Action? _inserted;
    private bool _isPastingText;

    private ImagePasting(TextBox box, Action? inserted)
    {
        _box = box;
        _inserted = inserted;
        box.PastingFromClipboard += Paste;
    }

    /// <param name="inserted">What is done once an image is in the text.</param>
    public static void AddTo(TextBox box, Action? inserted = null) => _ = new ImagePasting(box, inserted);

    /// <summary>
    /// Takes image files that are dropped anywhere on a sheet: in the box they
    /// are dropped on, or else in the last one.
    /// </summary>
    public static void TakeDropsOn(Control sheet, params TextBox[] boxes)
    {
        DragDrop.SetAllowDrop(sheet, true);
        DragDrop.AddDragOverHandler(sheet, (_, e) =>
        {
            e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        });
        DragDrop.AddDropHandler(sheet, (_, e) => Drop(e, boxes));
    }

    // An event handler, so it may be async void (ARCHITECTURE).
    private static async void Drop(DragEventArgs e, TextBox[] boxes)
    {
        var box = Array.Find(boxes, box => box.IsEffectivelyVisible && new Rect(box.Bounds.Size).Contains(e.GetPosition(box)))
            ?? boxes[^1];
        if (box.DataContext is not WritingViewModel writing
            || e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>().ToList() is not { Count: > 0 } files)
            return;

        e.Handled = true;
        Insert(box, await writing.AddImagesAsync([.. files.Select(WindowFilePicker.ToNewImage)]), writing);
    }

    /// <summary>
    /// Writes what stands for the images. Nothing when the sheet has gone over
    /// to another entry meanwhile.
    /// </summary>
    public static void Insert(TextBox box, string? words, WritingViewModel writing)
    {
        if (words is not null && box.DataContext == writing)
            TextEditing.Apply(box, from => Formatting.Insert(from, words));
    }

    // Looking at the clipboard has to be awaited and the text box does not
    // wait, so its own paste is always stopped, and asked for again when there
    // is only text.
    private async void Paste(object? sender, RoutedEventArgs e)
    {
        if (_isPastingText || _box.DataContext is not WritingViewModel writing
            || TopLevel.GetTopLevel(_box)?.Clipboard is not { } clipboard)
            return;

        e.Handled = true;

        // Files first, since a file manager also offers their paths as text.
        var files = (await clipboard.TryGetFilesAsync())?.OfType<IStorageFile>().ToList();
        if (files is { Count: > 0 })
        {
            Insert(await writing.AddImagesAsync([.. files.Select(WindowFilePicker.ToNewImage)]), writing);
            return;
        }

        // Then text, since a word processor also offers a picture of it.
        if (await clipboard.TryGetTextAsync() is { Length: > 0 } text)
        {
            var pasted = await writing.WithOwnImagesAsync(text);
            if (pasted != text)
                Insert(pasted, writing);
            else
                PasteText();
            return;
        }

        using var bitmap = await clipboard.TryGetBitmapAsync();
        if (bitmap is null)
            return;

        var image = new MemoryStream();
        bitmap.Save(image, PngBitmapEncoderOptions.Default);
        image.Position = 0;
        Insert(await writing.AddImagesAsync([new(PastedImageLabel, () => Task.FromResult<Stream>(image))]), writing);
    }

    private void Insert(string? words, WritingViewModel writing)
    {
        Insert(_box, words, writing);
        if (words is not null && _box.DataContext == writing)
            _inserted?.Invoke();
    }

    private void PasteText()
    {
        _isPastingText = true;
        try
        {
            _box.Paste();
        }
        finally
        {
            _isPastingText = false;
        }
    }
}
