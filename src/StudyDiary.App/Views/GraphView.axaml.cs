// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Making a graph from its formula, over the sheet.</summary>
public partial class GraphView : UserControl
{
    // The formula written in last: the buttons under it write there.
    private TextBox? _box;

    public GraphView()
    {
        InitializeComponent();
        Formulas.AddHandler(GotFocusEvent, (_, e) => _box = e.Source as TextBox ?? _box);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusSoon();
    }

    // The first formula that is not written yet, or the last one. Once its box
    // is there: a new line gets one when the window is next laid out.
    private void FocusSoon() => Dispatcher.UIThread.Post(() =>
    {
        var boxes = Boxes().ToList();
        if ((boxes.Find(box => string.IsNullOrEmpty(box.Text)) ?? boxes.LastOrDefault()) is not { } next)
            return;

        next.Focus();
        next.CaretIndex = next.Text?.Length ?? 0;
    }, DispatcherPriority.Loaded);

    private IEnumerable<TextBox> Boxes() => Formulas.GetVisualDescendants().OfType<TextBox>();

    private void OnKeyClick(object? sender, RoutedEventArgs e)
    {
        var boxes = Boxes().ToList();
        if (sender is not Button { DataContext: GraphKey key } || (_box is not null && boxes.Contains(_box) ? _box : boxes.LastOrDefault()) is not { } box)
            return;

        var selected = box.SelectedText;
        var start = Math.Min(box.SelectionStart, box.SelectionEnd);
        box.SelectedText = key.Before + selected + key.After;
        box.CaretIndex = start + key.Before.Length + (selected.Length > 0 ? selected.Length + key.After.Length : 0);
        box.Focus();
    }

    private void OnStartClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: GraphStart start })
            return;

        (DataContext as GraphViewModel)?.StartWith(start);
        FocusSoon();
    }

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        (DataContext as GraphViewModel)?.AddCurve();
        FocusSoon();
    }

    private void OnRemoveClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: GraphRow row })
            return;

        (DataContext as GraphViewModel)?.Remove(row);
        FocusSoon();
    }

    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        (DataContext as GraphViewModel)?.Clear();
        FocusSoon();
    }

    private void OnTurnBackClick(object? sender, RoutedEventArgs e) => (DataContext as GraphViewModel)?.TurnBack();

    // Not IsDefault and IsCancel on the buttons, which hear the keys from the whole window.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || DataContext is not GraphViewModel sheet)
            return;

        switch (e)
        {
            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None }:
                sheet.Cancel();
                break;
            case { Key: Key.Enter, KeyModifiers: KeyModifiers.None or KeyModifiers.Control }:
                sheet.Done();
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
