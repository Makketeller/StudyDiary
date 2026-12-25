// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The symbol panel. It says which symbol was picked; the sheet beside it
/// knows where to write it.
/// </summary>
public partial class SymbolsView : UserControl
{
    /// <summary>A symbol as its formula, or as LaTeX when that cannot be drawn.</summary>
    public static readonly IValueConverter Drawing = new FuncValueConverter<Symbol, Control?>(symbol =>
        symbol is null ? null
            : Formula.TryDraw(symbol.Drawn, isOnItsOwn: false, out _)
                ?? (Control)new TextBlock { Text = symbol.Drawn, FontFeatures = [] });

    public SymbolsView()
    {
        InitializeComponent();
        SearchBox.KeyDown += OnSearchKeyDown;
        // The best match is at the top, wherever the panel was scrolled to.
        SearchBox.TextChanged += (_, _) => Scroller.ScrollToHome();
        Pad.Drawn += OnStrokeDrawn;
    }

    public event Action<Symbol>? Picked;

    /// <summary>The Escape key was pressed: back to the text.</summary>
    public event Action? Left;

    /// <summary>
    /// At once, laid out first if it has only just been shown: letters typed
    /// straight after the key must not land in the entry.
    /// </summary>
    public void StartSearch()
    {
        UpdateLayout();
        SearchBox.SelectAll();
        SearchBox.Focus();
    }

    private void OnSymbolClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Symbol symbol })
            return;

        // The place to draw in stays, ready for the next symbol.
        (DataContext as SymbolsViewModel)?.ClearDrawing();
        Picked?.Invoke(symbol);
    }

    private void OnStrokeDrawn(IReadOnlyList<InkPoint> stroke)
    {
        (DataContext as SymbolsViewModel)?.AddStroke(stroke);
        Scroller.ScrollToHome();
    }

    private void OnUndoStrokeClick(object? sender, RoutedEventArgs e) => (DataContext as SymbolsViewModel)?.UndoStroke();

    private void OnClearClick(object? sender, RoutedEventArgs e) => (DataContext as SymbolsViewModel)?.ClearDrawing();

    private void OnSearchByNameClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SymbolsViewModel symbols)
            symbols.IsDrawing = false;
        StartSearch();
    }

    private void OnShowsAllClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SymbolsViewModel symbols)
            symbols.ShowsAll = !symbols.ShowsAll;
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when (DataContext as SymbolsViewModel)?.BestMatch is { } symbol:
                Picked?.Invoke(symbol);
                break;
            // Into what was found, where the arrow keys go on.
            case Key.Down when FirstFound() is { } first:
                first.Focus(NavigationMethod.Directional);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private Button? FirstFound() =>
        Scroller.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("symbol") && button.IsEffectivelyVisible);

    // Also from what was found.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is not { Handled: false, Key: Key.Escape, KeyModifiers: KeyModifiers.None })
            return;

        Left?.Invoke();
        e.Handled = true;
    }
}
