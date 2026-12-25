// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia.Controls;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class LookBackView : UserControl
{
    private LookBackViewModel? _lookBack;

    public LookBackView()
    {
        InitializeComponent();
        ArrowReading.AddTo(Page);
        DiaryKeys.Tell(AnotherButton, "Another day", DiaryKeys.AnotherDay);
        DiaryKeys.Tell(EarlierButton, "Earlier", DiaryKeys.EarlierDay);
        DiaryKeys.Tell(LaterButton, "Later", DiaryKeys.LaterDay);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_lookBack is not null)
            _lookBack.PropertyChanged -= OnLookBackChanged;

        _lookBack = DataContext as LookBackViewModel;
        if (_lookBack is not null)
            _lookBack.PropertyChanged += OnLookBackChanged;
    }

    // Another day is read from its top.
    private void OnLookBackChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LookBackViewModel.Date))
            Page.Offset = default;
    }
}
