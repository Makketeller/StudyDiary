// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class CaptureShortcutView : UserControl
{
    private CaptureShortcutViewModel? _shortcut;

    public CaptureShortcutView()
    {
        InitializeComponent();
        // Before any button sees them.
        KeysBox.AddHandler(KeyDownEvent, OnKeys, RoutingStrategies.Tunnel);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_shortcut is not null)
            _shortcut.PropertyChanged -= OnShortcutChanged;

        _shortcut = DataContext as CaptureShortcutViewModel;
        if (_shortcut is not null)
            _shortcut.PropertyChanged += OnShortcutChanged;
    }

    private void OnShortcutChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CaptureShortcutViewModel.IsAsking) && _shortcut is { IsAsking: true })
            FocusOnce.Shown(KeysBox);
    }

    private void OnKeys(object? sender, KeyEventArgs e)
    {
        // Tab goes on to Cancel, and Esc presses it.
        if (_shortcut is null || e.Key is Key.Tab or Key.Escape || IsHeldDown(e.Key))
            return;

        e.Handled = true;
        _shortcut.Press(new ShortcutKeys(
            NameOf(e.Key),
            Control: e.KeyModifiers.HasFlag(KeyModifiers.Control),
            Alt: e.KeyModifiers.HasFlag(KeyModifiers.Alt),
            Shift: e.KeyModifiers.HasFlag(KeyModifiers.Shift),
            Super: e.KeyModifiers.HasFlag(KeyModifiers.Meta)));
    }

    // Avalonia calls the digits D0 to D9, since a name can't be a digit.
    private static string NameOf(Key key) =>
        key is >= Key.D0 and <= Key.D9 ? (key - Key.D0).ToString() : key.ToString();

    private static bool IsHeldDown(Key key) => key
        is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    // The clipboard belongs to the window, so it is reached from here. An event
    // handler: it only awaits (ARCHITECTURE).
    private async void CopyCommand(object? sender, RoutedEventArgs e)
    {
        if (_shortcut?.CommandToSetByHand is { } command
            && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            await clipboard.SetTextAsync(command);
    }
}
