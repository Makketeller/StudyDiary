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
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Asks for the next days before the reader reaches the end of those here, so
/// the text has no pages to turn.
/// </summary>
public partial class LogReadingView : UserControl
{
    private LogReadingViewModel? _reading;

    public LogReadingView()
    {
        InitializeComponent();
        ArrowReading.AddTo(Page);
        // Raised too when the text or the window changes its height, so a text
        // shorter than the window fills up.
        Page.ScrollChanged += (_, _) => ReadOnNearTheEnd();
    }

    private void ReadOnNearTheEnd()
    {
        if (Page.Viewport.Height > 0 && Page.Offset.Y + 2 * Page.Viewport.Height > Page.Extent.Height)
            _reading?.ReadOn();
    }

    // Not IsCancel on the button, which hears the key from the whole window: a
    // sheet may lie over the text.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Escape)
            return;

        _reading?.Close();
        e.Handled = true;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_reading is not null)
            _reading.PropertyChanged -= OnReadingChanged;

        _reading = DataContext as LogReadingViewModel;
        if (_reading is not null)
        {
            _reading.PropertyChanged += OnReadingChanged;
            FocusOnce.Shown(Page);
        }
    }

    // Another beginning is read from its top. The button that led there may be
    // gone, and the keys go on scrolling.
    private void OnReadingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not nameof(LogReadingViewModel.Earlier))
            return;

        Page.Offset = default;
        FocusOnce.Shown(Page);
    }
}
