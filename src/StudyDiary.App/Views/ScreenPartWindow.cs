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
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace StudyDiary.App.Views;

/// <summary>
/// Covers a screen with a picture of itself, for the user to drag over the part
/// they want. Written without XAML, since all it does is draw.
/// </summary>
internal sealed class ScreenPartWindow : Window
{
    private static readonly IBrush Shade = new SolidColorBrush(Colors.Black, 0.45);
    private static readonly IPen Edge = new Pen(Brushes.White, 1.5);

    // A click without a drag marks nothing.
    private const double SmallestSide = 4;

    private readonly Bitmap _picture;
    private readonly Action<byte[]?> _answer;

    private Point? _from;
    private Rect _marked;

    private ScreenPartWindow(Screen screen, Bitmap picture, Action<byte[]?> answer)
    {
        _picture = picture;
        _answer = answer;

        WindowDecorations = WindowDecorations.None;
        ShowInTaskbar = false;
        Topmost = true;
        CanResize = false;
        Cursor = new Cursor(StandardCursorType.Cross);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = screen.Bounds.Position;
        Width = screen.Bounds.Width / screen.Scaling;
        Height = screen.Bounds.Height / screen.Scaling;
        // Transparent, and not null, which the mouse would go through.
        Background = Brushes.Transparent;
    }

    /// <summary>
    /// Covers all the screens until a part of one is marked. The part is a
    /// PNG, and null when the user pressed Esc or another mouse button.
    /// </summary>
    public static async Task<byte[]?> AskAsync(IReadOnlyList<(Screen Screen, Bitmap Picture)> screens)
    {
        var answer = new TaskCompletionSource<byte[]?>();
        var windows = screens
            .Select(each => new ScreenPartWindow(each.Screen, each.Picture, part => answer.TrySetResult(part)))
            .ToList();
        try
        {
            windows.ForEach(window => window.Show());
            windows.FirstOrDefault()?.Activate();
            return await answer.Task;
        }
        finally
        {
            windows.ForEach(window => window.Close());
            foreach (var (_, picture) in screens)
                picture.Dispose();
        }
    }

    /// <summary>
    /// The pixels under a rectangle of the window, whose size need not be the
    /// picture's: Windows can show everything larger.
    /// </summary>
    internal static PixelRect PixelsUnder(Rect marked, Size window, PixelSize picture)
    {
        var (across, down) = (picture.Width / window.Width, picture.Height / window.Height);
        var (left, top) = ((int)Math.Floor(marked.X * across), (int)Math.Floor(marked.Y * down));
        var (right, bottom) = ((int)Math.Ceiling(marked.Right * across), (int)Math.Ceiling(marked.Bottom * down));
        return new PixelRect(left, top, right - left, bottom - top)
            .Intersect(new PixelRect(picture));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _answer(null);
            return;
        }

        _from = e.GetPosition(this);
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_from is not { } from)
            return;

        _marked = new Rect(from, e.GetPosition(this)).Normalize().Intersect(new Rect(ClientSize));
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_from is null)
            return;

        _from = null;
        if (_marked.Width >= SmallestSide && _marked.Height >= SmallestSide)
            _answer(Cut(PixelsUnder(_marked, ClientSize, _picture.PixelSize)));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
            _answer(null);
    }

    // Alt+F4 is a change of mind too.
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _answer(null);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var all = new Rect(ClientSize);
        context.DrawImage(_picture, new Rect(_picture.Size), all);

        // Everything but the marked part is darker.
        context.DrawGeometry(Shade, null, new CombinedGeometry(
            GeometryCombineMode.Exclude, new RectangleGeometry(all), new RectangleGeometry(_marked)));
        if (_marked.Width > 0)
            context.DrawRectangle(Edge, _marked);
    }

    private byte[] Cut(PixelRect part)
    {
        using var cut = new RenderTargetBitmap(part.Size);
        using (var context = cut.CreateDrawingContext())
            context.DrawImage(_picture, part.ToRect(1), new Rect(part.Size.ToSize(1)));

        var image = new MemoryStream();
        cut.Save(image, PngBitmapEncoderOptions.Default);
        return image.ToArray();
    }
}
