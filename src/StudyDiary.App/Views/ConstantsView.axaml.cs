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
/// The panel of constants. Like the symbols', it says what was picked, and the
/// sheet beside it knows where to write it.
/// </summary>
public partial class ConstantsView : UserControl
{
    /// <summary>A constant as its formula, or as LaTeX when that cannot be drawn.</summary>
    public static readonly IValueConverter Drawing = new FuncValueConverter<string, Control?>(latex =>
        latex is null ? null
            : Formula.TryDraw(latex, isOnItsOwn: false, out _) ?? (Control)new TextBlock { Text = latex });

    public ConstantsView()
    {
        InitializeComponent();
        SearchBox.KeyDown += OnSearchKeyDown;
        SearchBox.TextChanged += (_, _) => Scroller.ScrollToHome();
    }

    public event Action<Constant>? Picked;

    /// <summary>The Escape key was pressed: back to the text.</summary>
    public event Action? Left;

    /// <summary>At once, laid out first, as <see cref="SymbolsView.StartSearch"/> does.</summary>
    public void StartSearch()
    {
        UpdateLayout();
        SearchBox.SelectAll();
        SearchBox.Focus();
    }

    private void OnConstantClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ConstantRow row })
            Picked?.Invoke(row.Constant);
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when (DataContext as ConstantsViewModel)?.BestMatch is { } constant:
                Picked?.Invoke(constant);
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
            .FirstOrDefault(button => button.Classes.Contains("constant") && button.IsEffectivelyVisible);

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
