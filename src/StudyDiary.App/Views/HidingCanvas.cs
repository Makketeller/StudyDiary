// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The figure whose parts are being hidden, as large as there is room for, and
/// the boxes on it. What the mouse does to them is up to
/// <see cref="HidingViewModel"/>, which counts in percent of the figure.
/// </summary>
public sealed class HidingCanvas : Control
{
    // For a large window on a screen that draws at double size.
    private const int GreatestWidth = 2400;

    // How near a corner the mouse has to be, and how large the corners are drawn.
    private const double Reach = 10;
    private const double CornerSize = 8;

    // The same in every theme, as in the paper reader: figures are mostly white.
    private static readonly IBrush Fill = new SolidColorBrush(Color.FromArgb(90, 40, 120, 220)).ToImmutable();
    private static readonly IBrush SelectedFill = new SolidColorBrush(Color.FromArgb(130, 40, 120, 220)).ToImmutable();
    private static readonly IPen Edge = new Pen(new SolidColorBrush(Color.FromRgb(30, 100, 200)), 1.5).ToImmutable();
    private static readonly IPen SelectedEdge = new Pen(new SolidColorBrush(Color.FromRgb(20, 70, 160)), 2.5).ToImmutable();

    private static readonly Cursor ToDraw = new(StandardCursorType.Cross);
    private static readonly Cursor ToMove = new(StandardCursorType.Hand);
    private static readonly Cursor TopLeft = new(StandardCursorType.TopLeftCorner);
    private static readonly Cursor TopRight = new(StandardCursorType.TopRightCorner);
    private static readonly Cursor BottomLeft = new(StandardCursorType.BottomLeftCorner);
    private static readonly Cursor BottomRight = new(StandardCursorType.BottomRightCorner);

    private HidingViewModel? _hiding;
    private ShownImage? _image;

    public HidingCanvas()
    {
        Focusable = true;
        FocusAdorner = null;
        Cursor = ToDraw;
        RenderOptions.SetBitmapInterpolationMode(this, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as HidingViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Follow(null);
    }

    private void Follow(HidingViewModel? hiding)
    {
        if (_hiding == hiding)
            return;

        if (_hiding is not null)
            _hiding.PropertyChanged -= OnHidingChanged;
        _image?.Bitmap.Dispose();
        _image = null;

        _hiding = hiding;
        if (hiding is null)
            return;

        hiding.PropertyChanged += OnHidingChanged;
        Load(hiding);
        FocusOnce.Shown(this);
    }

    private void OnHidingChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Load(HidingViewModel hiding)
    {
        // A large photo takes a while to read, and the window must not wait.
        var image = await Task.Run(() => Read(hiding.Open));
        if (_hiding != hiding)
        {
            image?.Bitmap.Dispose();
            return;
        }

        _image = image;
        InvalidateVisual();
    }

    // It was on screen a moment ago. If its file is gone since, there is only
    // nothing to draw on, and the sheet below says what is missing.
    private static ShownImage? Read(Func<Stream?> open)
    {
        try
        {
            using var file = open();
            return file is null ? null : ImageReader.Read(file, GreatestWidth);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return null;
        }
    }

    // Where the figure is: in the middle, and up to twice its size, so that
    // the small labels in a small figure can be hit.
    private Rect Place()
    {
        if (_image is null)
            return default;

        var pixels = _image.Bitmap.PixelSize;
        var height = _image.Width * pixels.Height / pixels.Width;
        // Room at the edges for the corners of a box that ends there.
        var room = Bounds.Size.Deflate(new Thickness(CornerSize));
        var scale = Math.Min(2, Math.Min(room.Width / _image.Width, room.Height / height));
        var size = new Size(_image.Width * scale, height * scale);
        return new Rect(Bounds.Size).CenterRect(new Rect(size));
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        // Everywhere, so that a box can be begun beside the figure.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

        var place = Place();
        if (_image is null || _hiding is null || place.Width <= 0)
            return;

        context.DrawImage(_image.Bitmap, place);

        for (var i = 0; i < _hiding.Parts.Length; i++)
        {
            var part = _hiding.Parts[i];
            var box = new Rect(
                place.X + part.Left / 100 * place.Width, place.Y + part.Top / 100 * place.Height,
                part.Width / 100 * place.Width, part.Height / 100 * place.Height);
            var isSelected = i == _hiding.Selected;
            context.DrawRectangle(isSelected ? SelectedFill : Fill, isSelected ? SelectedEdge : Edge, box);
            if (!isSelected)
                continue;

            foreach (var corner in new[] { box.TopLeft, box.TopRight, box.BottomLeft, box.BottomRight })
                context.DrawRectangle(Brushes.White, SelectedEdge, new Rect(corner, new Size()).Inflate(CornerSize / 2));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var place = Place();
        if (_hiding is null || place.Width <= 0 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        Focus();
        var (x, y) = InPercent(e.GetPosition(this), place);
        _hiding.Press(x, y, Reach / place.Width * 100, Reach / place.Height * 100);
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var place = Place();
        if (_hiding is null || place.Width <= 0)
            return;

        var (x, y) = InPercent(e.GetPosition(this), place);
        _hiding.DragTo(x, y);
        // The one it was pressed with stays until it is let go.
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            ShowHold(x, y, place);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _hiding?.Release();
        // What was just drawn can be picked up from here on.
        if (Place() is { Width: > 0 } place && InPercent(e.GetPosition(this), place) is var (x, y))
            ShowHold(x, y, place);
    }

    private void ShowHold(double x, double y, Rect place) =>
        Cursor = _hiding?.HoldAt(x, y, Reach / place.Width * 100, Reach / place.Height * 100) switch
        {
            Hold.Part => ToMove,
            Hold.TopLeft => TopLeft,
            Hold.TopRight => TopRight,
            Hold.BottomLeft => BottomLeft,
            Hold.BottomRight => BottomRight,
            _ => ToDraw,
        };

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _hiding?.Release();
    }

    private static (double X, double Y) InPercent(Point at, Rect place) =>
        ((at.X - place.X) / place.Width * 100, (at.Y - place.Y) / place.Height * 100);
}
