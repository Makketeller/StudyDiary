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
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class HelpView : UserControl
{
    private HelpViewModel? _help;

    public HelpView()
    {
        InitializeComponent();
        ArrowReading.AddTo(ShortcutsPage);
        WordsBox.KeyDown += OnBoxKeyDown;
    }

    // From the words straight to what they found.
    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.Down or Key.Enter, KeyModifiers: KeyModifiers.None })
            return;

        TopicList.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.IsEffectivelyVisible)
            ?.Focus(NavigationMethod.Tab);
        e.Handled = true;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_help is not null)
        {
            _help.PropertyChanged -= OnHelpChanged;
            _help.Opened -= TakeTheKeyboard;
        }

        _help = DataContext as HelpViewModel;
        if (_help is null)
            return;

        _help.PropertyChanged += OnHelpChanged;
        // Made only once it is shown, which is after the first event.
        _help.Opened += TakeTheKeyboard;
        TakeTheKeyboard();
    }

    // Words from last time are typed over.
    private void TakeTheKeyboard()
    {
        WordsBox.SelectAll();
        FocusOnce.Shown(InputElement? () => _help switch
        {
            { ShowsFullGuide: true } => BackFromGuide,
            { ShowsShortcuts: true } => ShortcutsPage,
            _ => WordsBox,
        });
    }

    // What was found is read from its top.
    private void OnHelpChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(HelpViewModel.Topics))
            TopicList.Offset = default;
    }
}
