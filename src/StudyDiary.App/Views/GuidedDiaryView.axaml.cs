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
using Avalonia.Layout;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>The diary, and the guides' box and ring over it (DESIGN §10).</summary>
public partial class GuidedDiaryView : UserControl
{
    // Where the box stands: clear of what is at the bottom right already.
    private const double Edge = 24;
    private const double OverButtons = 100;
    private const double UnderUndo = 88;
    private const double WritingSheetWidth = 1240;
    private const double SidePanelOfWriting = 260;
    private const double SidePanelOfReader = 360;

    private Window? _window;
    private DiaryViewModel? _diary;

    public GuidedDiaryView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => PlaceTheBox();
    }

    // On the window, which gets a key also when no control has the keyboard.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is not null)
            _window.KeyDown += OnWindowKeyDown;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
            _window.KeyDown -= OnWindowKeyDown;
        Follow(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as DiaryViewModel);
    }

    private void Follow(DiaryViewModel? diary)
    {
        if (_diary is not null)
            _diary.Guide.PropertyChanged -= OnGuideChanged;

        _diary = diary;
        if (diary is null)
            return;

        diary.Guide.PropertyChanged += OnGuideChanged;
        KeepOnePuff();
        PlaceTheBox();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.F1, KeyModifiers: KeyModifiers.None } || _diary is not { } diary)
            return;

        if (diary.Guide.IsShown)
            Box.TakeFocus();
        else if (diary.IsBrowsing)
            diary.OpenHelp();
        e.Handled = true;
    }

    // The guide looks at the diary whenever it changes, so this follows it too.
    private void OnGuideChanged(object? sender, PropertyChangedEventArgs e)
    {
        KeepOnePuff();
        PlaceTheBox();
    }

    // While Puff stands on the box it is nowhere else. What is set here comes
    // before the app's own setting, for everything in the diary.
    private void KeepOnePuff()
    {
        if (_diary is { Guide.HasPuff: true })
            Diary.Resources[ThemeKeeper.ShowsPuffResource] = false;
        else
            Diary.Resources.Remove(ThemeKeeper.ShowsPuffResource);
    }

    private void PlaceTheBox()
    {
        if (_diary is not { } diary)
            return;

        var hasSidePanel = diary.Writing is { IsCoveredBySheet: false } writing
            && (writing.Symbols.IsOpen || writing.Constants.IsOpen);
        var right = diary.Reader is not null ? SidePanelOfReader + Edge
            : hasSidePanel ? Math.Max(Edge, (Bounds.Width - WritingSheetWidth) / 2) + SidePanelOfWriting + Edge
            : 2 * Edge;

        // Where the buttons are in the middle, a small window has no room below them.
        double? fromTheTop = diary.Session is { IsSessionOver: true } ? UnderUndo
            : diary.PaperSheet is not null || diary.PracticeStart is not null ? Edge
            : null;
        Box.VerticalAlignment = fromTheTop is null ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        Box.Margin = fromTheTop is { } top
            ? new Thickness(0, top, right, 0)
            : new Thickness(0, 0, right, diary.IsBrowsing ? Edge : OverButtons);
    }
}
