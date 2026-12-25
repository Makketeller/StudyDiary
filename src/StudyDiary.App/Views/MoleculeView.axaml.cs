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
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Finding a molecule or putting one together, over the sheet.</summary>
public partial class MoleculeView : UserControl
{
    public MoleculeView()
    {
        InitializeComponent();
        SearchBox.KeyDown += OnSearchKeyDown;
        // What was chosen in the drawing stays what it is about, and the arrow
        // keys go on from there.
        Pieces.AddHandler(Button.ClickEvent, (_, _) => Canvas.Focus());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(SearchBox);
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MoleculeViewModel { IsSearching: true } sheet)
            return;

        switch (e.Key)
        {
            case Key.Enter:
                sheet.TakeBest();
                break;
            case Key.Down when Results.GetVisualDescendants().OfType<Button>().FirstOrDefault() is { } first:
                first.Focus(NavigationMethod.Directional);
                break;
            // The first press leaves the search, and only the next the sheet.
            case Key.Escape:
                sheet.Words = "";
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    // Not IsDefault and IsCancel on the buttons, which hear the keys from the
    // whole window. Delete and Ctrl+Z are the search box's while it is used.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || DataContext is not MoleculeViewModel sheet)
            return;

        switch (e)
        {
            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None } when sheet.IsSearching:
                sheet.Words = "";
                SearchBox.Focus();
                break;
            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None }:
                sheet.Cancel();
                break;
            case { Key: Key.Enter, KeyModifiers: KeyModifiers.None or KeyModifiers.Control }:
                sheet.Done();
                break;
            case { Key: Key.Delete or Key.Back, KeyModifiers: KeyModifiers.None }:
                sheet.Remove();
                break;
            case { Key: Key.Z, KeyModifiers: KeyModifiers.Control }:
                sheet.Undo();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnChoiceClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: MoleculeChoice choice })
            (DataContext as MoleculeViewModel)?.Take(choice);
        Canvas.Focus();
    }

    private void OnPieceClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: MoleculePiece piece })
            (DataContext as MoleculeViewModel)?.Add(piece);
    }

    private void OnElementClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ElementChoice element })
            (DataContext as MoleculeViewModel)?.ChangeTo(element.Symbol);
    }
}
