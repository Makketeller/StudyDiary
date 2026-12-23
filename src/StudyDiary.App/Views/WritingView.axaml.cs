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
using Avalonia.Threading;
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

    // The one of the two boxes written in last: a button writes there.
    private TextBox _box;
    private bool _isPreviewWaiting;

    public WritingView()
    {
        InitializeComponent();
        _box = TitleBox;
        TitleBox.GotFocus += (_, _) => _box = TitleBox;
        BodyBox.GotFocus += (_, _) => _box = BodyBox;
        // Before the divider itself, which looks at the rows when it is pressed.
        Divider.AddHandler(PointerPressedEvent, (_, _) => ShareHeight(), RoutingStrategies.Tunnel);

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

        TitleBox.PastingFromClipboard += PasteImages;
        BodyBox.PastingFromClipboard += PasteImages;

        TitleBox.TextChanged += (_, _) => PreviewSoon();
        BodyBox.TextChanged += (_, _) => PreviewSoon();
        // An image just added is drawn later than the words around it.
        Preview.ScrollChanged += (_, e) =>
        {
            if (e.ExtentDelta.Y != 0)
                FollowInPreview();
        };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(TitleBox);
    }

    // The preview

    // Typing goes before drawing: the preview waits until no key does, and is
    // then drawn once for all of them.
    private void PreviewSoon()
    {
        if (_isPreviewWaiting)
            return;

        _isPreviewWaiting = true;
        Dispatcher.UIThread.Post(() =>
        {
            _isPreviewWaiting = false;
            PreviewTitle.Text = TitleBox.Text;
            PreviewText.Text = BodyBox.Text;
            // Its new height is known once it has been laid out.
            Dispatcher.UIThread.Post(FollowInPreview, DispatcherPriority.Background);
        }, DispatcherPriority.Background);
    }

    // Keeps what is being written in sight. Where it is drawn is guessed from
    // how far into the text it is, so nothing moves while it is well in view.
    private void FollowInPreview()
    {
        var length = _box.Text?.Length ?? 0;
        var page = Preview.Viewport.Height;
        if (length == 0 || Preview.Extent.Height <= page)
            return;

        var drawn = _box == TitleBox ? PreviewTitle.Bounds : PreviewText.Bounds;
        var place = drawn.Top + drawn.Height * _box.CaretIndex / length;
        if (place < Preview.Offset.Y + page * 0.1 || place > Preview.Offset.Y + page * 0.9)
            Preview.Offset = new Vector(0, Math.Clamp(place - page / 2, 0, Preview.Extent.Height - page));
    }

    // Images

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void ChooseImages(TextBox box)
    {
        if (DataContext is WritingViewModel writing)
            Insert(box, await writing.ChooseImagesAsync(), writing);
    }

    // Looking at the clipboard has to be awaited and the text box does not
    // wait, so its own paste is always stopped, and asked for again when there
    // is only text.
    private async void PasteImages(object? sender, RoutedEventArgs e)
    {
        if (_isPastingText || DataContext is not WritingViewModel writing
            || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        var box = (TextBox)sender!;

        e.Handled = true;

        // Files first, since a file manager also offers their paths as text.
        var files = (await clipboard.TryGetFilesAsync())?.OfType<IStorageFile>().ToList();
        if (files is { Count: > 0 })
        {
            Insert(box, await writing.AddImagesAsync([.. files.Select(WindowFilePicker.ToNewImage)]), writing);
            return;
        }

        // Then text, since a word processor also offers a picture of it.
        if (await clipboard.TryGetTextAsync() is { Length: > 0 } text)
        {
            var pasted = await writing.WithOwnImagesAsync(text);
            if (pasted != text)
                Insert(box, pasted, writing);
            else
                PasteText(box);
            return;
        }

        using var bitmap = await clipboard.TryGetBitmapAsync();
        if (bitmap is null)
            return;

        var image = new MemoryStream();
        bitmap.Save(image, PngBitmapEncoderOptions.Default);
        image.Position = 0;
        Insert(box, await writing.AddImagesAsync([new(PastedImageLabel, () => Task.FromResult<Stream>(image))]), writing);
    }

    private void PasteText(TextBox box)
    {
        _isPastingText = true;
        try
        {
            box.Paste();
        }
        finally
        {
            _isPastingText = false;
        }
    }

    // Nothing when the sheet has gone over to another entry meanwhile.
    private void Insert(TextBox box, string? words, WritingViewModel writing)
    {
        if (words is not null && DataContext == writing)
            Apply(box, from => Formatting.Insert(from, words));
    }

    // Buttons

    private void Offer(
        Button button, string name, Key key, KeyModifiers modifiers, Func<SelectedText, SelectedText> format) =>
        Offer(button, name, key, modifiers, box => Apply(box, format));

    private void Offer(Button button, string name, Key key, KeyModifiers modifiers, Action<TextBox> act)
    {
        var gesture = new KeyGesture(key, modifiers);
        ToolTip.SetTip(button, $"{name} ({gesture})");
        AutomationProperties.SetName(button, name);

        button.Click += (_, _) => act(_box);
        TitleBox.KeyDown += OnKeyDown;
        BodyBox.KeyDown += OnKeyDown;

        void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Handled || !gesture.Matches(e))
                return;

            act((TextBox)sender!);
            e.Handled = true;
        }
    }

    // From here on the question is as high as it is dragged, not as its text.
    // Shares rather than heights, so that both still fit in a smaller window.
    private void ShareHeight()
    {
        foreach (var row in new[] { Boxes.RowDefinitions[0], Boxes.RowDefinitions[2] })
            row.Height = new GridLength(row.ActualHeight, GridUnitType.Star);
        TitleBox.MaxHeight = double.PositiveInfinity;
    }

    // Only the part that differs is typed over, as one step, so Ctrl+Z takes
    // back exactly what the button did.
    private static void Apply(TextBox box, Func<SelectedText, SelectedText> format)
    {
        var old = box.Text ?? "";
        // A selection made backwards has its start after its end.
        var made = format(new(
            old,
            Math.Min(box.SelectionStart, box.SelectionEnd),
            Math.Max(box.SelectionStart, box.SelectionEnd)));

        var shorter = Math.Min(old.Length, made.Text.Length);
        var before = 0;
        while (before < shorter && old[before] == made.Text[before])
            before++;
        var after = 0;
        while (after < shorter - before && old[^(after + 1)] == made.Text[^(after + 1)])
            after++;

        box.Focus();
        box.SelectionStart = before;
        box.SelectionEnd = old.Length - after;
        box.SelectedText = made.Text[before..(made.Text.Length - after)];
        // The cursor at the start and the selection drawn from there, as when it
        // is made by hand. Anywhere else, the End and Home keys go wrong after it.
        box.CaretIndex = made.Start;
        box.SelectionEnd = made.End;
    }
}
