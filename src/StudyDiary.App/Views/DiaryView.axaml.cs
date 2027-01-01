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
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class DiaryView : UserControl
{
    // What a key does, and whether it may now. The view model says what may be
    // done; which key it is, is the view's (ARCHITECTURE).
    private sealed record DiaryKey(
        KeyGesture Gesture, Action<DiaryViewModel> Do, Func<DiaryViewModel, bool>? May = null);

    // The day over an entry, and all the buttons beside it.
    private const double RoomForZoom = 470;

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
        // The day has the room first. Its keys work all the same.
        Page.SizeChanged += (_, e) => PageZoomButtons.IsVisible = e.NewSize.Width >= RoomForZoom;
        ZoomKeys.HearWheel(EntryPage, () => _diary?.PageZoom);

        // Before the list takes the sideways arrows, which do nothing in it.
        AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);

        // The button and its key are given together, so they cannot come to
        // mean different things.
        Offer(NewEntryButton, "New entry", DiaryKeys.NewEntry, diary => diary.StartNewEntry());
        Offer(CaptureButton, "A small window for an entry or a line in the daily log", DiaryKeys.QuickCapture,
            diary => diary.OpenQuickCapture());
        Offer(ReviewButton, "Review", DiaryKeys.Review, diary => diary.StartReview());
        DiaryKeys.Tell(ReviewButton, "Review", DiaryKeys.Review, HelpTopic.HowAReviewIsMixed);
        Offer(PracticeButton, "Free practice", DiaryKeys.Practice, diary => diary.AskHowToPractise());
        OfferPlace(DiaryButton, "Diary", Key.D1, diary => diary.ShowWholeDiary());
        OfferPlace(LogButton, "Daily log", Key.D2, diary => diary.OpenDailyLog());
        OfferPlace(PapersButton, "Papers", Key.D3, diary => diary.OpenPapers());
        OfferPlace(LookBackButton, "Look back", Key.D4, diary => diary.OpenLookBack());
        OfferPlace(SearchButton, "Search", Key.D5, diary => diary.OpenSearch());
        OfferPlace(YourDataButton, "Your data", Key.D6, diary => diary.OpenYourData());
        Offer(SettingsButton, "Settings", DiaryKeys.Settings, diary => diary.ToggleSettings());

        Offer(EditButton, "Edit", DiaryKeys.Edit, diary => diary.StartEdit(), CanActOnTheEntry);
        Offer(DeleteButton, "Delete", DiaryKeys.Delete, diary => diary.AskToDeleteEntry(),
            diary => CanActOnTheEntry(diary) && !IsTyping());
        Offer(BackToLookBackButton, "Back to Look back", DiaryKeys.Back, diary => diary.GoBackToLookBack(),
            diary => diary.CanGoBackToLookBack);
        Offer(ReviewTheseButton, "Review only these", DiaryKeys.ReviewThese, diary => diary.StartFilteredReview(),
            diary => diary is { ShowsEntries: true, Filter.IsOn: true, Rows.Count: > 0 });
        DiaryKeys.Tell(ShowEverythingButton, "Show everything", PlaceKey(Key.D1));

        DiaryKeys.Tell(EntryTags.AddTagButton, "Add tag", DiaryKeys.Tag);
        DiaryKeys.Tell(EntryTags.AddSourceButton, "Add source", DiaryKeys.AddSource);

        // Those without a button here, or with one on a page of its own.
        Hear(DiaryKeys.Tag, diary => diary.StartTagging(), CanActOnTheEntry);
        Hear(DiaryKeys.AddSource, diary => diary.StartSourcing(),
            diary => CanActOnTheEntry(diary) && diary.CanAddSource);
        Hear(DiaryKeys.Filter, Filter, diary => diary.ShowsEntries);
        Hear(DiaryKeys.WriteInLog, WriteInLog);
        Hear(DiaryKeys.Find, Find);

        Hear(DiaryKeys.AddPaper, AddPaper);
        Hear(DiaryKeys.Edit, diary => diary.Papers.Edit(), CanActOnThePaper);
        Hear(DiaryKeys.Delete, diary => diary.Papers.AskToDelete(), diary => CanActOnThePaper(diary) && !IsTyping());
        Hear(DiaryKeys.WriteFromPaper, diary => diary.Papers.WriteFromIt(), CanActOnThePaper);
        Hear(DiaryKeys.Filter, diary => diary.Papers.ShowInDiary(),
            diary => CanActOnThePaper(diary) && diary.Papers.HasEntries);
        Hear(DiaryKeys.OpenElsewhere, diary => diary.Papers.OpenPdfElsewhere(),
            diary => CanActOnThePaper(diary) && diary.Papers.SelectedRow is { HasPdf: true });

        Hear(DiaryKeys.EarlierDay, diary => diary.LookBack.ShowEarlier(),
            diary => diary is { ShowsLookBack: true, LookBack.Earlier: not null } && !IsTyping());
        Hear(DiaryKeys.LaterDay, diary => diary.LookBack.ShowLater(),
            diary => diary is { ShowsLookBack: true, LookBack.Later: not null } && !IsTyping());
        Hear(DiaryKeys.EarlierDay, diary => diary.DailyLog.ShowEarlier(),
            diary => diary is { ShowsDailyLog: true, DailyLog: { ShowsDay: true, EarlierDay: not null } } && !IsTyping());
        Hear(DiaryKeys.LaterDay, diary => diary.DailyLog.ShowLater(),
            diary => diary is { ShowsDailyLog: true, DailyLog: { ShowsDay: true, LaterDay: not null } } && !IsTyping());
        Hear(DiaryKeys.AnotherDay, diary => diary.LookBack.ShowAnother(),
            diary => diary is { ShowsLookBack: true, LookBack.CanShowAnother: true });
    }

    private static bool CanActOnTheEntry(DiaryViewModel diary) =>
        diary is { ShowsEntries: true, SelectedEntry: not null, CanChooseAction: true };

    private static bool CanActOnThePaper(DiaryViewModel diary) =>
        diary is { ShowsPapers: true, Papers: { SelectedRow: not null, IsConfirmingDelete: false } };

    private bool IsTyping() => FocusedElement() is TextBox;

    private void Hear(KeyGesture gesture, Action<DiaryViewModel> act, Func<DiaryViewModel, bool>? may = null) =>
        _keys.Add(new DiaryKey(gesture, act, may));

    private void Offer(
        Button button, string name, KeyGesture gesture, Action<DiaryViewModel> act, Func<DiaryViewModel, bool>? may = null)
    {
        DiaryKeys.Tell(button, name, gesture);
        Hear(gesture, act, may);
    }

    private static KeyGesture PlaceKey(Key key) => new(key, KeyModifiers.Control);

    // Also from the place itself, the keyboard goes to what is on it.
    private void OfferPlace(Button button, string name, Key key, Action<DiaryViewModel> open) =>
        Offer(button, name, PlaceKey(key), diary =>
        {
            open(diary);
            FocusThePlace();
        });

    private static void WriteInLog(DiaryViewModel diary)
    {
        diary.OpenDailyLog();
        diary.DailyLog.Write();
    }

    private static void AddPaper(DiaryViewModel diary)
    {
        diary.OpenPapers();
        diary.Papers.Add();
    }

    // Unfolds the filter and goes into it, or folds it up again.
    private void Filter(DiaryViewModel diary)
    {
        diary.Filter.IsUnfolded = !diary.Filter.IsUnfolded;
        if (diary.Filter.IsUnfolded)
            FocusOnce.Shown(() => FilterPart.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(), _how);
        else
            FocusThePlace();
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
        if (e.Handled || _diary is not { IsBrowsing: true } diary)
            return;

        // One key can mean something else on another page.
        if (_keys.Find(key => Matches(key.Gesture, e) && key.May?.Invoke(diary) != false) is { } pressed)
            WithTheRing(() => pressed.Do(diary));
        else if (!StepSideways(e) && !StepBack(e)
            && !(diary is { ShowsEntries: true, SelectedEntry: not null } && ZoomKeys.Do(e, KeyModifiers.Control, diary.PageZoom)))
            return;

        e.Handled = true;
    }

    private void WithTheRing(Action move)
    {
        _how = NavigationMethod.Tab;
        move();
        _how = NavigationMethod.Unspecified;
    }

    // The menu, the list and the page lie beside each other, and the arrow keys
    // go from one to the next. Within a part they go from button to button by
    // themselves (Look.axaml), so only what they left over is heard here.

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is Visual source && source.FindAncestorOfType<ListBox>(includeSelf: true) is { } list
            && list.Classes.Contains("rows"))
            e.Handled = StepSideways(e);
    }

    // Out of the page also where the arrow keys do something else, as on a
    // surface, which they turn.
    private bool StepBack(KeyEventArgs e)
    {
        if (e is not { Key: Key.Escape, KeyModifiers: KeyModifiers.None } || !Places.IsKeyboardFocusWithin
            // A question or a box that shows takes the key itself.
            || this.GetVisualDescendants().OfType<Button>().Any(button => button is { IsCancel: true, IsEffectivelyVisible: true }))
            return false;

        WithTheRing(FocusThePlace);
        return true;
    }

    private bool StepSideways(KeyEventArgs e)
    {
        if (e is not { Key: Key.Left or Key.Right, KeyModifiers: KeyModifiers.None } || IsTyping())
            return false;

        var isInMenu = Menu.IsKeyboardFocusWithin;
        var isInList = OnScreen<ListBox>("rows") is { IsKeyboardFocusWithin: true };
        if (!isInMenu && !Places.IsKeyboardFocusWithin)
            return false;

        WithTheRing(() =>
        {
            if (e.Key == Key.Right && isInMenu)
                FocusThePlace();
            else if (e.Key == Key.Right)
                FocusOnce.Shown(
                    () => isInList && OnScreen<ScrollViewer>("text") is { } page ? ArrowReading.StartOn(page) : null, _how);
            else if (!isInMenu && !isInList && OnScreen<ListBox>("rows") is not null)
                FocusThePlace();
            else if (!isInMenu)
                FocusOnce.Shown(() => OnScreen<Button>("here"), _how);
        });
        return true;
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
        if (e is { Handled: false, Key: Key.Escape, KeyModifiers: KeyModifiers.None }
            && FilterPart.IsKeyboardFocusWithin && _diary is { Filter.IsUnfolded: true } diary)
        {
            WithTheRing(() => Filter(diary));
            e.Handled = true;
            return;
        }

        if (e is not { Handled: false, Key: Key.Down or Key.Enter, KeyModifiers: KeyModifiers.None, Source: Visual source }
            || source.FindAncestorOfType<TextBox>(includeSelf: true) is not { } box || !box.Classes.Contains("find"))
            return;

        WithTheRing(FocusThePlace);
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
                return OnScreen<Control>("start") switch
                {
                    ScrollViewer page => ArrowReading.StartOn(page),
                    { } place => place,
                    null => FirstButton(),
                };

            var chosen = Math.Max(list.SelectedIndex, 0);
            list.ScrollIntoView(chosen);
            return list.ContainerFromIndex(chosen);
        }, how);
    }

    // The one that begins an empty page.
    private Button? FirstButton() =>
        Places.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("accent") && button.IsEffectivelyVisible);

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
