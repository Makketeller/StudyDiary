// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class DiaryView : UserControl
{
    private Window? _window;
    private DiaryViewModel? _diary;

    public DiaryView()
    {
        InitializeComponent();
        KeepPageInSight(Panes);
    }

    // A list keeps the width it was dragged to, but in a window made smaller
    // it may not push the page beside it out.
    internal static void KeepPageInSight(Grid panes) =>
        panes.SizeChanged += (_, e) =>
        {
            var (list, page) = (panes.ColumnDefinitions[0], panes.ColumnDefinitions[2]);
            list.MaxWidth = Math.Max(list.MinWidth, e.NewSize.Width - page.MinWidth);
        };

    // Coming back to the window is when someone would see yesterday called
    // "Today".
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is not null)
            _window.Activated += OnWindowActivated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
            _window.Activated -= OnWindowActivated;
        Follow(null);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnWindowActivated(object? sender, EventArgs e) => _diary?.NoticeANewDay();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as DiaryViewModel);
    }

    // Whenever the diary comes on screen the focus is on Review, so a session
    // can be started from the keyboard too.

    private void Follow(DiaryViewModel? diary)
    {
        if (_diary is not null)
            _diary.PropertyChanged -= OnDiaryChanged;

        _diary = diary;
        if (diary is null)
            return;

        diary.PropertyChanged += OnDiaryChanged;
        FocusOnce.Shown(ReviewButton);
    }

    private void OnDiaryChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DiaryViewModel.ShowsDiary) && _diary is { ShowsDiary: true })
            FocusOnce.Shown(ReviewButton);
    }
}
