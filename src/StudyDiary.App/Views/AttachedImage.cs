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
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Views;

/// <summary>
/// One image in an entry, or a note of which one is missing. The file is read
/// each time this comes on screen, and a missing one is looked for again when
/// the user returns to the window, perhaps from putting it back.
/// </summary>
public sealed class AttachedImage(ImagePart part, IAttachments attachments) : Decorator
{
    // Twice the page's width, for a screen that draws at double size.
    private const int GreatestWidth = 1320;

    private Bitmap? _bitmap;
    private bool _isOnScreen;
    private Window? _window;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isOnScreen = true;
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is not null)
            _window.Activated += LookAgain;
        Load();
    }

    private void LookAgain(object? sender, EventArgs e)
    {
        if (_bitmap is null)
            Load();
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Load()
    {
        // A large photo takes a while to read, and the window must not wait.
        var (image, problem) = await Task.Run(Read);
        if (!_isOnScreen || _bitmap is not null)
        {
            image?.Bitmap.Dispose();
            return;
        }

        _bitmap = image?.Bitmap;
        Child = image is null ? Note(problem) : Picture(image);
    }

    // A picture on screen takes megabytes, so it goes at once and does not
    // wait for the garbage collector, which can't see how large it is.
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _isOnScreen = false;
        if (_window is not null)
            _window.Activated -= LookAgain;
        _window = null;
        Child = null;
        _bitmap?.Dispose();
        _bitmap = null;
    }

    private (ShownImage? Image, string Problem) Read()
    {
        try
        {
            using var file = attachments.Open(part.Name);
            return file is null
                ? (null, $"This image is missing. Its file, {part.Name}, is not in the diary's attachments folder.")
                : (ImageReader.Read(file, GreatestWidth), $"This image can't be read. Its file is {part.Name}.");
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return (null, $"This image can't be read. {e.Message}");
        }
    }

    private Image Picture(ShownImage image)
    {
        // Never larger than it is, which would only blur it.
        var picture = new Image
        {
            Source = image.Bitmap,
            MaxWidth = image.Width,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        RenderOptions.SetBitmapInterpolationMode(picture, BitmapInterpolationMode.HighQuality);
        AutomationProperties.SetName(picture, part.Label);
        return picture;
    }

    // The name the user knows it by comes first (DESIGN §7).
    private Border Note(string problem) => new()
    {
        Classes = { "missing" },
        Child = new StackPanel
        {
            Children =
            {
                new SelectableTextBlock { Text = part.Label, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                new SelectableTextBlock { Classes = { "muted" }, Text = problem, TextWrapping = TextWrapping.Wrap },
            },
        },
    };
}
