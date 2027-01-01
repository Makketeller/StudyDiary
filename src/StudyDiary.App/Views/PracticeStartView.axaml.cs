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
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class PracticeStartView : UserControl
{
    public PracticeStartView()
    {
        InitializeComponent();
        TagFinding.List = TagList;
        // Before the list takes Enter for choosing a row that is chosen already.
        ChoiceList.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // On the choice, so that the arrow keys change it and Enter starts.
        FocusOnce.Shown(
            () => ChoiceList.IsEffectivelyVisible ? ChoiceList.ContainerFromIndex(ChoiceList.SelectedIndex) : CancelButton,
            NavigationMethod.Tab);
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.Enter, KeyModifiers: KeyModifiers.None }
            || DataContext is not PracticeStartViewModel { CanStart: true } practice)
            return;

        practice.Start();
        e.Handled = true;
    }
}
