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
using Avalonia.Interactivity;

namespace StudyDiary.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        ThemeList.AddHandler(KeyDownEvent, OnThemeKeyDown, RoutingStrategies.Tunnel);
    }

    // The list would wear each theme that a sideways arrow passes, but not
    // those that the other two do. All four only pass, and Enter chooses.
    private void OnThemeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Key: Key.Left or Key.Right, KeyModifiers: KeyModifiers.None, Source: ListBoxItem theme })
            return;

        var next = ThemeList.IndexFromContainer(theme) + (e.Key == Key.Right ? 1 : -1);
        ThemeList.ContainerFromIndex(next)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(() => ThemeList.ContainerFromIndex(ThemeList.SelectedIndex));
    }
}
