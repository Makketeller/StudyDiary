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
        // The keys that move a box are heard there.
        AddButton.Click += (_, _) => Canvas.Focus();
        RemoveButton.Click += (_, _) => Canvas.Focus();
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

            case { Key: Key.N, KeyModifiers: KeyModifiers.None }:
                hiding.Add();
                Canvas.Focus();
                e.Handled = true;
                break;

            // From a button these go to the next button, or press it.
            case { KeyModifiers: KeyModifiers.None or KeyModifiers.Shift } when Canvas.IsFocused:
                e.Handled = DoToTheBox(hiding, e.Key, isSize: e.KeyModifiers == KeyModifiers.Shift);
                break;
        }
    }

    private static bool DoToTheBox(HidingViewModel hiding, Key key, bool isSize)
    {
        if (key == Key.Space)
        {
            hiding.SelectNext();
            return true;
        }

        (int Right, int Down)? step = key switch
        {
            Key.Left => (-1, 0),
            Key.Right => (1, 0),
            Key.Up => (0, -1),
            Key.Down => (0, 1),
            _ => null,
        };
        if (step is not var (right, down))
            return false;

        if (isSize)
            hiding.GrowBy(right, down);
        else
            hiding.MoveBy(right, down);
        return true;
    }
}
