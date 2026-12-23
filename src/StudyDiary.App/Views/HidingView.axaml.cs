// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Marking the parts of a figure that review covers, over the sheet.</summary>
public partial class HidingView : UserControl
{
    public HidingView()
    {
        InitializeComponent();
    }

    // Escape and Enter belong to the Cancel and Done buttons.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || DataContext is not HidingViewModel hiding)
            return;

        switch (e)
        {
            case { Key: Key.Delete or Key.Back, KeyModifiers: KeyModifiers.None }:
                hiding.DeleteSelected();
                e.Handled = true;
                break;

            case { Key: Key.Z, KeyModifiers: KeyModifiers.Control }:
                hiding.Undo();
                e.Handled = true;
                break;
        }
    }
}
