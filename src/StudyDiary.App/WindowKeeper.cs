// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App;

/// <summary>
/// Puts the window back where it was the last time, and remembers where it
/// is when the app closes.
/// </summary>
internal sealed class WindowKeeper
{
    // How much of the window's top edge must be on a screen, in pixels, for
    // someone to be able to take hold of it.
    private const int EnoughToGrab = 120;

    private readonly Window _window;
    private readonly AppSettings _settings;

    // Where the window is when it is not maximized.
    private PixelPoint _position;
    private Size _size;

    private WindowKeeper(Window window, AppSettings settings)
    {
        _window = window;
        _settings = settings;
        _size = new Size(window.Width, window.Height);
    }

    /// <summary>Call before the window is shown, so it does not jump.</summary>
    public static WindowKeeper PutBack(Window window, AppSettings settings)
    {
        var keeper = new WindowKeeper(window, settings);
        keeper.PutBack();

        // Not when it opens: on Linux the position is then still without the
        // title bar, and would creep up the screen with every start.
        window.PositionChanged += (_, _) => keeper.Follow();
        window.Resized += (_, _) => keeper.Follow();
        return keeper;
    }

    /// <summary>
    /// Remembers where the window is. Not worth a word when it fails: the
    /// app is closing, and the next start opens where it did before.
    /// </summary>
    public async Task RememberAsync()
    {
        Follow();
        try
        {
            await _settings.RememberWindowAsync(new WindowPlacement(
                _position.X, _position.Y, _size.Width, _size.Height,
                _window.WindowState == WindowState.Maximized));
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    private void PutBack()
    {
        if (_settings.Window is not { Width: > 0, Height: > 0 } last)
            return;

        _window.Width = Math.Max(last.Width, _window.MinWidth);
        _window.Height = Math.Max(last.Height, _window.MinHeight);
        _size = new Size(_window.Width, _window.Height);

        // A screen may have been unplugged since. The size is then kept, and
        // the system finds the window a place.
        var position = new PixelPoint(last.X, last.Y);
        if (CanBeGrabbed(position, _size))
        {
            _window.WindowStartupLocation = WindowStartupLocation.Manual;
            _window.Position = position;
            _position = position;
        }

        if (last.IsMaximized)
            _window.WindowState = WindowState.Maximized;
    }

    private bool CanBeGrabbed(PixelPoint position, Size size) =>
        _window.Screens.All.Any(screen =>
        {
            var topEdge = new PixelRect(
                position, new PixelSize((int)(size.Width * screen.Scaling), EnoughToGrab));
            var visible = screen.WorkingArea.Intersect(topEdge);
            return visible.Width >= EnoughToGrab && visible.Height > EnoughToGrab / 2;
        });

    private void Follow()
    {
        if (_window.WindowState != WindowState.Normal)
            return;

        _position = _window.Position;
        _size = _window.ClientSize;
    }
}
