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

    public YourDataView()
    {
        InitializeComponent();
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
                FocusOnce.Shown(opener);
        }
        else
        {
            _openedWith = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as InputElement;
            FocusOnce.Shown(BackButton);
        }
    }
}
