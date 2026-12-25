// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The small window of quick capture. The shortcut opens it as the only window of a
/// process of its own, and the menu beside the diary.
/// </summary>
public partial class CaptureWindow : Window
{
    public CaptureWindow()
    {
        InitializeComponent();
        PicturesRow.PropertyChanged += (_, change) =>
        {
            if (change.Property == IsVisibleProperty)
                MakeRoomForPictures();
        };
        // Before the text box, which would make a line break of Ctrl+Enter.
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        StartWriting();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is CaptureViewModel capture)
            capture.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName is nameof(CaptureViewModel.IsLogPost))
                    StartWriting();
            };
    }

    private void StartWriting() =>
        (DataContext is CaptureViewModel { IsLogPost: true } ? LogSheet : EntrySheet).Start();

    // Below the text, which keeps the room it had.
    private void MakeRoomForPictures()
    {
        var room = PicturesRow.Height + PicturesRow.Margin.Top;
        Height = Math.Max(MinHeight, PicturesRow.IsVisible ? Height + room : Height - room);
    }

    // Closing cannot await, so it is turned down until the words are kept. Not
    // when the computer is shutting down: nothing holds that up.
    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (DataContext is not CaptureViewModel { CanClose: false } capture)
            return;

        e.Cancel = e.CloseReason != WindowCloseReason.OSShutdown;
        await capture.CancelAsync();
    }

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        // While the keys are being changed, these are for that.
        if (DataContext is not CaptureViewModel { ShowsShortcut: false } capture)
            return;

        switch (e)
        {
            case { Key: Key.Enter, KeyModifiers: KeyModifiers.Control }:
                capture.Save();
                e.Handled = true;
                break;

            case { Key: Key.S, KeyModifiers: KeyModifiers.Control | KeyModifiers.Shift }:
                TakeScreenshot(this, e);
                e.Handled = true;
                break;

            case { Key: Key.Tab, KeyModifiers: KeyModifiers.Control }:
                capture.ShowOther();
                e.Handled = true;
                break;

            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None }:
                capture.Cancel();
                e.Handled = true;
                break;
        }
    }

    // An event handler: it only awaits (ARCHITECTURE).
    private async void TakeScreenshot(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not CaptureViewModel capture)
            return;

        await capture.AddScreenshotAsync();
        StartWriting();
    }
}
