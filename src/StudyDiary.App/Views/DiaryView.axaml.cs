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
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class DiaryView : UserControl
{
    /// <summary>Writes in the daily log from any place in the diary.</summary>
    internal static readonly KeyGesture WriteInLogKey = new(Key.N, KeyModifiers.Control | KeyModifiers.Shift);

    // What a key does, and whether it may now. The view model says what may be
    // done; which key it is, is the view's (ARCHITECTURE).
    private sealed record DiaryKey(
        KeyGesture Gesture, Action<DiaryViewModel> Do, Func<DiaryViewModel, bool>? May = null);

    private readonly List<DiaryKey> _keys = [];

    // How the focus moves: with a ring around it once a key moved it.
    private NavigationMethod _how = NavigationMethod.Unspecified;

    private Window? _window;
    private DiaryViewModel? _diary;

    public DiaryView()
    {
        InitializeComponent();
        KeepPageInSight(Panes);
        ArrowReading.AddTo(EntryPage);

        // The button and its key are given together, so they cannot come to
        // mean different things.
        Offer(NewEntryButton, "New entry", Key.N, diary => diary.StartNewEntry());
        _keys.Add(new DiaryKey(WriteInLogKey, WriteInLog));
        Offer(ReviewButton, "Review", Key.R, diary => diary.StartReview());
        Offer(PracticeButton, "Free practice", Key.P, diary => diary.AskHowToPractise());
        OfferPlace(DiaryButton, "Diary", Key.D1, diary => diary.ShowWholeDiary());
        OfferPlace(LogButton, "Daily log", Key.D2, diary => diary.OpenDailyLog());
        OfferPlace(PapersButton, "Papers", Key.D3, diary => diary.OpenPapers());
        OfferPlace(LookBackButton, "Look back", Key.D4, diary => diary.OpenLookBack());
        OfferPlace(SearchButton, "Search", Key.D5, diary => diary.OpenSearch());
        OfferPlace(YourDataButton, "Your data", Key.D6, diary => diary.OpenYourData());
        Offer(SettingsButton, "Settings", new KeyGesture(Key.OemComma, KeyModifiers.Control), diary => diary.ToggleSettings());

        Offer(EditButton, "Edit", Key.E, diary => diary.StartEdit(), CanActOnTheEntry);
        _keys.Add(new DiaryKey(new KeyGesture(Key.T, KeyModifiers.Control), diary => diary.StartTagging(), CanActOnTheEntry));
        Offer(DeleteButton, "Delete", new KeyGesture(Key.Delete), diary => diary.AskToDeleteEntry(),
            diary => CanActOnTheEntry(diary) && FocusedElement() is not TextBox);

        _keys.Add(new DiaryKey(new KeyGesture(Key.F, KeyModifiers.Control), Find));
    }

    private static bool CanActOnTheEntry(DiaryViewModel diary) =>
        diary is { ShowsEntries: true, SelectedEntry: not null, CanChooseAction: true };

    private void Offer(
        Button button, string name, Key key, Action<DiaryViewModel> act, Func<DiaryViewModel, bool>? may = null) =>
        Offer(button, name, new KeyGesture(key, KeyModifiers.Control), act, may);

    private void Offer(
        Button button, string name, KeyGesture gesture, Action<DiaryViewModel> act, Func<DiaryViewModel, bool>? may = null)
    {
        ToolTip.SetTip(button, $"{name} ({Written(gesture)})");
        _keys.Add(new DiaryKey(gesture, act, may));
    }

    // Also from the place itself, the keyboard goes to what is on it.
    private void OfferPlace(Button button, string name, Key key, Action<DiaryViewModel> open) =>
        Offer(button, name, key, diary =>
        {
            open(diary);
            FocusThePlace();
        });

    private static string Written(KeyGesture gesture) => gesture.Key switch
    {
        >= Key.D1 and <= Key.D9 => $"Ctrl+{gesture.Key - Key.D0}",
        Key.OemComma => "Ctrl+,",
        _ => gesture.ToString(),
    };

    private static void WriteInLog(DiaryViewModel diary)
    {
        diary.OpenDailyLog();
        diary.DailyLog.Write();
    }

    // In the list on screen when it can be searched, and otherwise everywhere.
    private void Find(DiaryViewModel diary)
    {
        if (OnScreen<TextBox>("find") is { } box)
            FocusOnce.Shown(() => { box.SelectAll(); return box; });
        else
            diary.OpenSearch();
    }

    private T? OnScreen<T>(string role) where T : Control =>
        this.GetVisualDescendants().OfType<T>()
            .FirstOrDefault(control => control.Classes.Contains(role) && control.IsEffectivelyVisible);

    private object? FocusedElement() => TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();

    // Listened for on the window, so they work wherever the last click put the
    // focus, and only once a box has passed on them.
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || _diary is not { IsBrowsing: true } diary
            || _keys.Find(key => Matches(key.Gesture, e)) is not { } pressed || pressed.May?.Invoke(diary) == false)
            return;

        _how = NavigationMethod.Tab;
        pressed.Do(diary);
        _how = NavigationMethod.Unspecified;
        e.Handled = true;
    }

    // A figure by its place too: on a French keyboard the key marked 1 types "&".
    private static bool Matches(KeyGesture gesture, KeyEventArgs pressed) =>
        gesture.Matches(pressed)
        || (gesture.Key is >= Key.D1 and <= Key.D9
            && pressed.KeyModifiers == gesture.KeyModifiers
            && (pressed.PhysicalKey == PhysicalKey.Digit1 + (gesture.Key - Key.D1)
                || pressed.Key == Key.NumPad1 + (gesture.Key - Key.D1)));

    // From the box over a list straight into what it found.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is not { Handled: false, Key: Key.Down or Key.Enter, KeyModifiers: KeyModifiers.None, Source: Visual source }
            || source.FindAncestorOfType<TextBox>(includeSelf: true) is not { } box || !box.Classes.Contains("find"))
            return;

        _how = NavigationMethod.Tab;
        FocusThePlace();
        _how = NavigationMethod.Unspecified;
        e.Handled = true;
    }

    // To the chosen row of the list, or to the page where there is no list.
    // Search takes the keyboard by itself.
    private void FocusThePlace()
    {
        var how = _how;
        FocusOnce.Shown(() =>
        {
            if (OnScreen<ListBox>("rows") is not { } list)
                return OnScreen<ScrollViewer>("start");

            var chosen = Math.Max(list.SelectedIndex, 0);
            list.ScrollIntoView(chosen);
            return list.ContainerFromIndex(chosen);
        }, how);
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
        {
            _window.Activated += OnWindowActivated;
            _window.KeyDown += OnWindowKeyDown;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
        {
            _window.Activated -= OnWindowActivated;
            _window.KeyDown -= OnWindowKeyDown;
        }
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
        switch (e.PropertyName)
        {
            case nameof(DiaryViewModel.ShowsDiary) when _diary is { ShowsDiary: true }:
                FocusOnce.Shown(ReviewButton);
                break;

            // A sheet has closed, and took the keyboard with it.
            case nameof(DiaryViewModel.IsBrowsing) when _diary is { IsBrowsing: true }:
                FocusThePlace();
                break;

            // Also when a click elsewhere, such as on what was found, led here.
            case nameof(DiaryViewModel.ShowsEntries) when _diary is { ShowsEntries: true, IsBrowsing: true }:
            case nameof(DiaryViewModel.ShowsDailyLog) when _diary is { ShowsDailyLog: true, IsBrowsing: true }:
            case nameof(DiaryViewModel.ShowsPapers) when _diary is { ShowsPapers: true, IsBrowsing: true }:
            case nameof(DiaryViewModel.ShowsLookBack) when _diary is { ShowsLookBack: true, IsBrowsing: true }:
            case nameof(DiaryViewModel.ShowsYourData) when _diary is { ShowsYourData: true, IsBrowsing: true }:
                FocusThePlace();
                break;

            // The buttons it was asked with are gone while the question shows.
            case nameof(DiaryViewModel.EntryToDelete) when _diary is { IsConfirmingDelete: true }:
                FocusOnce.Shown(KeepButton, _how);
                break;

            // Not from someone who is looking for the next entry.
            case nameof(DiaryViewModel.CanChooseAction)
                when _diary is { CanChooseAction: true, IsBrowsing: true, ShowsEntries: true }
                    && !(FocusedElement() is TextBox box && box.Classes.Contains("find")):
                FocusThePlace();
                break;
        }
    }
}
