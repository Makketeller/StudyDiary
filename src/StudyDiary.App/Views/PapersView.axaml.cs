// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class PapersView : UserControl
{
    private const string CopyText = "Copy BibTeX";

    private readonly DispatcherTimer _copied = new() { Interval = TimeSpan.FromSeconds(2) };

    public PapersView()
    {
        InitializeComponent();
        DiaryView.KeepPageInSight(Panes);
        // Before the list takes Enter for choosing a row that is chosen already.
        Papers.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
        CopyButton.Content = CopyText;
        _copied.Tick += (_, _) =>
        {
            _copied.Stop();
            CopyButton.Content = CopyText;
        };
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.Enter, KeyModifiers: KeyModifiers.None }
            || DataContext is not PapersViewModel { SelectedRow.HasPdf: true, IsConfirmingDelete: false } papers)
            return;

        papers.ReadPdf();
        e.Handled = true;
    }

    // The clipboard belongs to the window, so it is reached from here
    // (ARCHITECTURE). async void, as every event handler that waits.
    private async void CopyBibTeX(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PapersViewModel { SelectedRow.BibTeX: { } bibTeX }
            || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        await clipboard.SetTextAsync(bibTeX);
        CopyButton.Content = "Copied";
        _copied.Stop();
        _copied.Start();
    }
}
