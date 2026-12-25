// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
        WordsBox.KeyDown += OnBoxKeyDown;
    }

    // From the words straight to what they found.
    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.Down or Key.Enter, KeyModifiers: KeyModifiers.None })
            return;

        Results.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.IsEffectivelyVisible)
            ?.Focus(NavigationMethod.Tab);
        e.Handled = true;
    }

    // And back to them, from the buttons right under them or from anywhere.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var isBack = e.Key == Key.Escape || (e.Key == Key.Up && e.Source is Button button && button.Classes.Contains("chip"));
        if (e is not { Handled: false, KeyModifiers: KeyModifiers.None } || !isBack || WordsBox.IsFocused)
            return;

        TakeTheKeyboard();
        e.Handled = true;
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
