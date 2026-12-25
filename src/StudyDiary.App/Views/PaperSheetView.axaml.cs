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
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class PaperSheetView : UserControl
{
    private TopLevel? _window;

    public PaperSheetView()
    {
        InitializeComponent();
        SaveKeys.AddTo(this, SaveButton);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(PdfButton);
        // On the window, since Remove takes the focus with it when it goes.
        _window = TopLevel.GetTopLevel(this);
        if (_window is not null)
            _window.KeyDown += OnWindowKeyDown;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
            _window.KeyDown -= OnWindowKeyDown;
        base.OnDetachedFromVisualTree(e);
    }

    // As on the writing sheet: Esc only goes to the button when pressing it
    // would throw something away.
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.Escape, KeyModifiers: KeyModifiers.None }
            || DataContext is not PaperSheetViewModel sheet)
            return;

        if (sheet.CancelLosesWords)
            CancelButton.Focus(NavigationMethod.Tab);
        else
            sheet.Cancel();
        e.Handled = true;
    }
}
