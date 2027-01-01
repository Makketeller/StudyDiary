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

namespace StudyDiary.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        PassingArrows.AddTo(ThemeList);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(() => ThemeList.ContainerFromIndex(ThemeList.SelectedIndex));
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        // The keyboard comes back to where it left from.
        if (DataContext is SettingsViewModel settings)
            settings.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName == nameof(SettingsViewModel.Wardrobe) && settings.Wardrobe is null)
                    FocusOnce.Shown(WardrobeButton);
            };
    }
}
