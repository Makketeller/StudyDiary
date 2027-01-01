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
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>The box to find a tag in, over tags to press.</summary>
public partial class TagFinderView : UserControl
{
    public TagFinderView()
    {
        InitializeComponent();
        WordsBox.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>The tags it stands over, where the arrow down goes.</summary>
    public Control? List { get; set; }

    // With nothing typed Enter and Esc are the sheet's, as everywhere on it.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not TagFinder finder || e.KeyModifiers != KeyModifiers.None)
            return;

        if (e.Key == Key.Down)
            List?.GetVisualDescendants().OfType<Button>().FirstOrDefault()?.Focus(NavigationMethod.Tab);
        else if (e.Key == Key.Enter && finder.Words.Length > 0)
            finder.TurnTheFirst();
        else if (e.Key == Key.Escape && finder.Words.Length > 0)
            finder.Words = "";
        else
            return;

        e.Handled = true;
    }
}
