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

public partial class YourDataView : UserControl
{
    private YourDataViewModel? _yourData;
    private InputElement? _openedWith;

    // With a ring around it for who opened the part with a key.
    private NavigationMethod _how;

    public YourDataView()
    {
        InitializeComponent();
        ArrowReading.AddTo(Page);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_yourData is not null)
            _yourData.PropertyChanged -= OnYourDataChanged;

        _yourData = DataContext as YourDataViewModel;
        if (_yourData is not null)
            _yourData.PropertyChanged += OnYourDataChanged;
    }

    // Not IsCancel on the way back, which hears the key from the whole window:
    // the settings may lie over the page, and the key is for them then.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Escape || _yourData is not { ShowsOverview: false })
            return;

        _yourData.ShowOverview();
        e.Handled = true;
    }

    // Each part is read from its top. The button that opened it goes out of
    // sight and would take the keyboard with it, so that goes to the way back,
    // and from there to the same button again.
    private void OnYourDataChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not nameof(YourDataViewModel.Heading))
            return;

        Page.Offset = default;
        if (_yourData!.Heading is null)
        {
            if (_openedWith is { } opener)
                FocusOnce.Shown(opener, _how);
        }
        else
        {
            _openedWith = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as InputElement;
            _how = _openedWith is { } button && button.Classes.Contains(":focus-visible")
                ? NavigationMethod.Tab
                : NavigationMethod.Unspecified;
            FocusOnce.Shown(BackButton, _how);
        }
    }
}
