// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class DailyLogView : UserControl
{
    public DailyLogView()
    {
        InitializeComponent();
        DiaryView.KeepPageInSight(Panes);
        ArrowReading.AddTo(DayPage);
        FocusOnce.WhileAsking(Question, KeepButton, Days);
        DiaryKeys.Tell(WriteButton, "Write for today", DiaryKeys.WriteInLog);
        // Hidden only while the log is read, which took the keyboard with it.
        Panes.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && Panes.IsVisible)
                FocusOnce.ChosenRow(Days);
        };
        // Before the list takes Enter for choosing a row that is chosen already.
        Days.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.Enter, KeyModifiers: KeyModifiers.None }
            || DataContext is not DailyLogViewModel { HasPosts: true, IsConfirmingDelete: false } log)
            return;

        log.Read();
        e.Handled = true;
    }
}
