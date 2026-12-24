// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// An image with its hidden parts on it: covered, each until it is clicked, or
/// outlined, so that what was asked for can be told from the rest.
/// </summary>
public sealed class CoveredPicture : Panel
{
    private readonly Image _image = new()
    {
        Stretch = Stretch.Uniform,
        StretchDirection = StretchDirection.DownOnly,
    };

    private ImmutableArray<HiddenPart> _hidden = [];
    private bool _areCovered;

    public CoveredPicture()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        RenderOptions.SetBitmapInterpolationMode(_image, BitmapInterpolationMode.HighQuality);
        Children.Add(_image);
    }

    /// <param name="label">What a screen reader calls it.</param>
    internal void Show(ShownImage? image, string label)
    {
        _image.Source = image?.Bitmap;
        // Never larger than it is, which would only blur it.
        _image.MaxWidth = image?.Width ?? double.PositiveInfinity;
        AutomationProperties.SetName(_image, label);
    }

    public ImmutableArray<HiddenPart> Hidden
    {
        get => _hidden;
        set
        {
            _hidden = value;
            PutCoversOn();
        }
    }

    /// <summary>Covered in review until the answer shows, and otherwise outlined.</summary>
    public bool AreCovered
    {
        get => _areCovered;
        set
        {
            if (_areCovered == value)
                return;

            _areCovered = value;
            PutCoversOn();
        }
    }

    /// <summary>Lifts the first cover still on. False when none is.</summary>
    public bool LiftNext()
    {
        if (!AreCovered || Covers.FirstOrDefault(cover => !cover.Classes.Contains("lifted")) is not { } next)
            return false;

        next.Classes.Add("lifted");
        next.BringIntoView();
        return true;
    }

    private IEnumerable<Button> Covers => Children.OfType<Button>();

    private void PutCoversOn()
    {
        Children.RemoveRange(1, Children.Count - 1);
        for (var i = 0; i < _hidden.Length; i++)
        {
            // Not focusable: Space must go on to mean Reveal after a click.
            var cover = new Button { Classes = { "partCover" }, Focusable = false, IsHitTestVisible = AreCovered };
            cover.Classes.Set("lifted", !AreCovered);
            cover.Click += (_, _) => cover.Classes.Set("lifted", !cover.Classes.Contains("lifted"));
            AutomationProperties.SetName(cover, $"Hidden part {i + 1}");
            Children.Add(cover);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _image.Measure(availableSize);
        foreach (var cover in Covers)
            cover.Measure(_image.DesiredSize);
        return _image.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = _image.DesiredSize;
        _image.Arrange(new Rect(size));
        foreach (var (cover, part) in Covers.Zip(_hidden))
            cover.Arrange(new Rect(
                part.Left / 100 * size.Width, part.Top / 100 * size.Height,
                part.Width / 100 * size.Width, part.Height / 100 * size.Height));
        return finalSize;
    }
}
