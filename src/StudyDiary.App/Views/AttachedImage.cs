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
using Avalonia.Threading;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Views;

/// <summary>
/// One image in an entry, or a note of which one is missing. The file is read
/// each time this comes on screen, and a missing one is looked for again when
/// the user returns to the window, perhaps from putting it back.
/// </summary>
public sealed class AttachedImage : Decorator
{
    // Twice the page's width, for a screen that draws at double size.
    private const int GreatestWidth = 1320;

    private readonly IAttachments _attachments;
    private ImagePart _part;
    private ShownImage? _image;
    private string _problem = "";
    private bool _isOnScreen;
    private Window? _window;

    public AttachedImage(ImagePart part, IAttachments attachments)
    {
        _part = part;
        _attachments = attachments;
    }

    /// <summary>The image. A new one has the same name, and perhaps another label.</summary>
    public ImagePart Part
    {
        get => _part;
        set
        {
            _part = value;
            if (Child is not null)
                Show();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isOnScreen = true;
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is not null)
            _window.Activated += LookAgain;
        if (_image is null)
            Load();
    }

    private void LookAgain(object? sender, EventArgs e)
    {
        if (_image is null)
            Load();
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Load()
    {
        // A large photo takes a while to read, and the window must not wait.
        var (image, problem) = await Task.Run(() => Read(_attachments, Part.Name));
        if (!_isOnScreen || _image is not null)
        {
            image?.Bitmap.Dispose();
            return;
        }

        _image = image;
        _problem = problem;
        Show();
    }

    private void Show() => Child = _image is null ? Note() : Picture(_image);

    // A picture on screen takes megabytes, so it goes by itself and does not
    // wait for the garbage collector, which can't see how large it is. Only not
    // at once: EntryText may be about to put it back in another place.
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _isOnScreen = false;
        if (_window is not null)
            _window.Activated -= LookAgain;
        _window = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (_isOnScreen)
                return;

            Child = null;
            _image?.Bitmap.Dispose();
            _image = null;
        });
    }

    private static (ShownImage? Image, string Problem) Read(IAttachments attachments, string name)
    {
        try
        {
            using var file = attachments.Open(name);
            return file is null
                ? (null, $"This image is missing. Its file, {name}, is not in the diary's attachments folder.")
                : (ImageReader.Read(file, GreatestWidth), $"This image can't be read. Its file is {name}.");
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
        AutomationProperties.SetName(picture, Part.Label);
        return picture;
    }

    // The name the user knows it by comes first (DESIGN §7).
    private Border Note() => new()
    {
        Classes = { "missing" },
        Child = new StackPanel
        {
            Children =
            {
                new SelectableTextBlock { Text = Part.Label, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                new SelectableTextBlock { Classes = { "muted" }, Text = _problem, TextWrapping = TextWrapping.Wrap },
            },
        },
    };
}
