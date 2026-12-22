// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The sheet an entry is written on. What a formatting button writes is
/// decided by <see cref="Formatting"/>; this puts it into the text box.
/// </summary>
public partial class WritingView : UserControl
{
    // An image on the clipboard has no name of its own.
    private const string PastedImageLabel = "Pasted image";

    private bool _isPastingText;

    public WritingView()
    {
        InitializeComponent();

        // The button and its key are given together, so they cannot come to
        // mean different things.
        Offer(BoldButton, "Bold", Key.B, KeyModifiers.Control, Formatting.Bold);
        Offer(ItalicButton, "Italic", Key.I, KeyModifiers.Control, Formatting.Italic);
        Offer(HeadingButton, "Heading", Key.H, KeyModifiers.Control, Formatting.Heading);
        Offer(BulletsButton, "Bulleted list", Key.L, KeyModifiers.Control, Formatting.BulletList);
        Offer(NumbersButton, "Numbered list", Key.L, KeyModifiers.Control | KeyModifiers.Shift, Formatting.NumberedList);
        Offer(LinkButton, "Link", Key.K, KeyModifiers.Control, Formatting.Link);
        Offer(CodeButton, "Code", Key.E, KeyModifiers.Control, Formatting.Code);
        Offer(ImageButton, "Image", Key.I, KeyModifiers.Control | KeyModifiers.Shift, ChooseImages);

        BodyBox.PastingFromClipboard += PasteImages;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(TitleBox);
    }

    // Images

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void ChooseImages()
    {
        if (DataContext is WritingViewModel writing)
            Insert(await writing.ChooseImagesAsync(), writing);
    }

    // Looking at the clipboard has to be awaited and the text box does not
    // wait, so its own paste is always stopped, and asked for again when there
    // is only text.
    private async void PasteImages(object? sender, RoutedEventArgs e)
    {
        if (_isPastingText || DataContext is not WritingViewModel writing
            || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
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

    private void PasteText()
    {
        _isPastingText = true;
        try
        {
            BodyBox.Paste();
        }
        finally
        {
            _isPastingText = false;
        }
    }

    // Nothing when the sheet has gone over to another entry meanwhile.
    private void Insert(string? words, WritingViewModel writing)
    {
        if (words is not null && DataContext == writing)
            Apply(from => Formatting.Insert(from, words));
    }

    // Buttons

    private void Offer(
        Button button, string name, Key key, KeyModifiers modifiers, Func<SelectedText, SelectedText> format) =>
        Offer(button, name, key, modifiers, () => Apply(format));

    private void Offer(Button button, string name, Key key, KeyModifiers modifiers, Action act)
    {
        var gesture = new KeyGesture(key, modifiers);
        ToolTip.SetTip(button, $"{name} ({gesture})");
        AutomationProperties.SetName(button, name);

        button.Click += (_, _) => act();
        BodyBox.KeyDown += (_, e) =>
        {
            if (e.Handled || !gesture.Matches(e))
                return;

            act();
            e.Handled = true;
        };
    }

    // Only the part that differs is typed over, as one step, so Ctrl+Z takes
    // back exactly what the button did.
    private void Apply(Func<SelectedText, SelectedText> format)
    {
        var old = BodyBox.Text ?? "";
        // A selection made backwards has its start after its end.
        var made = format(new(
            old,
            Math.Min(BodyBox.SelectionStart, BodyBox.SelectionEnd),
            Math.Max(BodyBox.SelectionStart, BodyBox.SelectionEnd)));

        var shorter = Math.Min(old.Length, made.Text.Length);
        var before = 0;
        while (before < shorter && old[before] == made.Text[before])
            before++;
        var after = 0;
        while (after < shorter - before && old[^(after + 1)] == made.Text[^(after + 1)])
            after++;

        BodyBox.Focus();
        BodyBox.SelectionStart = before;
        BodyBox.SelectionEnd = old.Length - after;
        BodyBox.SelectedText = made.Text[before..(made.Text.Length - after)];
        BodyBox.SelectionStart = made.Start;
        BodyBox.SelectionEnd = made.End;
    }
}
