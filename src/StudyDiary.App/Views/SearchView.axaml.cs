// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Threading;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class SearchView : UserControl
{
    private SearchViewModel? _search;

    public SearchView()
    {
        InitializeComponent();
        // Other words find other things, which begin at the top.
        WordsBox.TextChanged += (_, _) => Results.Offset = default;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_search is not null)
            _search.Opened -= TakeTheKeyboard;

        _search = DataContext as SearchViewModel;
        if (_search is null)
            return;

        // Made only once it is shown, which is after the first event.
        _search.Opened += TakeTheKeyboard;
        TakeTheKeyboard();
    }

    // The old words are selected, so typing replaces them.
    private void TakeTheKeyboard()
    {
        FocusOnce.Shown(WordsBox);
        Dispatcher.UIThread.Post(WordsBox.SelectAll, DispatcherPriority.Input);
    }
}
