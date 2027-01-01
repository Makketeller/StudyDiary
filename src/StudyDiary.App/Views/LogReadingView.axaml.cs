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
using Avalonia.Input;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The daily log as a book, over the whole window: the book itself, the ways to
/// turn its pages, and the slip with what was learned on a day.
/// </summary>
public partial class LogReadingView : UserControl
{
    // Text on a page is still large enough beside the arrows in this one.
    private const double NarrowestWithArrowsBeside = 1040;

    private LogReadingViewModel? _reading;

    public LogReadingView()
    {
        InitializeComponent();
        EarlierButton.Click += (_, _) => Book.TurnBack();
        LaterButton.Click += (_, _) => Book.TurnOver();
        Book.Opened += ShowWaysOn;
        Around.PointerPressed += (_, _) => _reading?.CloseSlip();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AskAboutMotion();
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void AskAboutMotion() => Book.IsStill = await SystemMotion.IsReducedAsync();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_reading is not null)
            _reading.PropertyChanged -= OnReadingChanged;

        _reading = DataContext as LogReadingViewModel;
        Book.Read(_reading);
        if (_reading is not null)
        {
            _reading.PropertyChanged += OnReadingChanged;
            FocusOnce.Shown(Book);
        }
    }

    private void OnReadingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LogReadingViewModel.Slip))
            FocusOnce.Shown(() => SlipPlace.IsVisible ? CloseSlipButton : Book);
    }

    // At the first and the last page an arrow would lead nowhere.
    private void ShowWaysOn()
    {
        var hadTheKeyboard = EarlierButton.IsFocused || LaterButton.IsFocused;
        EarlierButton.IsVisible = Book.HasEarlier;
        LaterButton.IsVisible = Book.HasLater;
        if (hadTheKeyboard && !EarlierButton.IsFocused && !LaterButton.IsFocused)
            FocusOnce.Shown(Book);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _reading is not { } reading)
            return;

        if (reading.Slip is not null)
        {
            if (e is { Key: Key.Escape, KeyModifiers: KeyModifiers.None })
                reading.CloseSlip();
            // The pages under it stay where they are.
            else if (e.Key is not (Key.Left or Key.Right or Key.PageUp or Key.PageDown or Key.Home or Key.End or Key.Space))
                return;
        }
        else if (e is { Key: Key.Right or Key.PageDown or Key.Space, KeyModifiers: KeyModifiers.None })
            Book.TurnOver();
        else if (e is { Key: Key.Left or Key.PageUp, KeyModifiers: KeyModifiers.None } or { Key: Key.Space, KeyModifiers: KeyModifiers.Shift })
            Book.TurnBack();
        else if (e is { Key: Key.Home, KeyModifiers: KeyModifiers.None })
            reading.Place = 0;
        else if (e is { Key: Key.End, KeyModifiers: KeyModifiers.None })
            reading.Place = reading.LastPlace;
        else if (e is { Key: Key.Escape, KeyModifiers: KeyModifiers.None })
            reading.Close();
        else
            return;

        e.Handled = true;
    }

    // Beside the book, or under it where every bit of its width counts.
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        var isNarrow = e.NewSize.Width < NarrowestWithArrowsBeside;
        Grid.SetRow(EarlierButton, isNarrow ? 1 : 0);
        Grid.SetRow(LaterButton, isNarrow ? 1 : 0);
        Grid.SetColumn(Room, isNarrow ? 0 : 1);
        Grid.SetColumnSpan(Room, isNarrow ? 3 : 1);
        Room.Margin = isNarrow ? new Thickness(0, 34, 0, 0) : new Thickness(18, 0);
        Room.MaxWidth = Book.LargestScale * Book.WholeWidth;
    }
}
