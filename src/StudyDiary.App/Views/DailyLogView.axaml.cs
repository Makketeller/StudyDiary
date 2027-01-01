// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The daily log: a day, all days, or the book over both. This keeps the
/// keyboard where the next action is, and says what is on a day that is pointed
/// at.
/// </summary>
public partial class DailyLogView : UserControl
{
    private DailyLogViewModel? _log;

    public DailyLogView()
    {
        InitializeComponent();
        ArrowReading.AddTo(DayPage);
        ArrowReading.AddTo(AllDaysPage);
        DiaryKeys.Tell(WriteButton, "Write about today", DiaryKeys.WriteInLog);
        SaveKeys.AddTo(WritingPlace, SaveButton);
        // An image is seen on the sheet, and not where only words show.
        ImagePasting.AddTo(WordsBox, inserted: () => _log?.WriteOnTheSheet());

        Question.PropertyChanged += (_, e) =>
        {
            if (e.Property != IsVisibleProperty)
                return;

            if (Question.IsVisible)
                FocusOnce.Shown(KeepButton, NavigationMethod.Tab);
            else
                StartOnThePage();
        };

        MonthList.AddHandler(PointerMovedEvent, (_, e) => Hint(DayAt(e.Source)), handledEventsToo: true);
        MonthList.PointerExited += (_, _) => Hint(null);
        MonthList.AddHandler(GotFocusEvent, (_, e) => Hint(DayAt(e.Source)));
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_log is not null)
            _log.PropertyChanged -= OnLogChanged;

        _log = DataContext as DailyLogViewModel;
        if (_log is not null)
            _log.PropertyChanged += OnLogChanged;
        SayWhereTheArrowsLead();
    }

    private void OnLogChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            // Another day is read from its top. An arrow that leads nowhere is
            // gone, and the keyboard with it.
            case nameof(DailyLogViewModel.Heading):
                DayPage.Offset = default;
                KeepTheKeyboard();
                break;

            // The last of the two, so both are known.
            case nameof(DailyLogViewModel.LaterDay):
                SayWhereTheArrowsLead();
                break;

            case nameof(DailyLogViewModel.Writing) when _log is { Writing: not null }:
                FocusOnce.Shown(() =>
                {
                    WordsBox.CaretIndex = WordsBox.Text?.Length ?? 0;
                    WritingPlace.BringIntoView();
                    return WordsBox;
                });
                break;

            case nameof(DailyLogViewModel.Writing):
                KeepTheKeyboard();
                break;

            case nameof(DailyLogViewModel.ShowsAllDays) when _log is { ShowsAllDays: true }:
                Hint(null);
                AllDaysPage.Offset = default;
                FocusOnce.Shown(ChosenDay, NavigationMethod.Tab);
                break;

            case nameof(DailyLogViewModel.ShowsDay) when _log is { ShowsDay: true }:
                StartOnThePage();
                break;
        }
    }

    private void SayWhereTheArrowsLead()
    {
        Say(EarlierButton, _log?.EarlierDay, DiaryKeys.EarlierDay);
        Say(LaterButton, _log?.LaterDay, DiaryKeys.LaterDay);

        static void Say(Button button, string? day, KeyGesture key)
        {
            if (day is null)
                return;

            DiaryKeys.Tell(button, day, key);
            AutomationProperties.SetName(button, day);
        }
    }

    // Only if it was here: the menu may have it.
    private void KeepTheKeyboard()
    {
        if (IsKeyboardFocusWithin)
            FocusOnce.Shown(() => IsKeyboardFocusWithin && HasTheKeyboardInSight() ? null : Start(), NavigationMethod.Tab);
    }

    private bool HasTheKeyboardInSight() =>
        TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Visual { IsEffectivelyVisible: true };

    private void StartOnThePage() => FocusOnce.Shown(Start, NavigationMethod.Tab);

    private InputElement? Start() =>
        Day.IsEffectivelyVisible ? ArrowReading.StartOn(DayPage)
        : AllDays.IsEffectivelyVisible ? ChosenDay()
        : null;

    // The one they were opened from, or the newest.
    private Button? ChosenDay()
    {
        var days = MonthList.GetVisualDescendants().OfType<Button>().ToList();
        return days.Find(day => day.Classes.Contains("here"))
            ?? days.LastOrDefault(day => day.DataContext is LogDayRow row && row.Day == _log?.Months[0].Days[^1].Day);
    }

    private static LogDayRow? DayAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<Button>(includeSelf: true)?.DataContext as LogDayRow;

    private void Hint(LogDayRow? day)
    {
        NoDayHint.IsVisible = day is null;
        DayHint.IsVisible = day is not null;
        if (day is null)
            return;

        DayHintName.Text = day.Name;
        DayHintLine.Pieces = day.Preview;
    }

    // Not IsCancel on a button, which hears the key from the whole window: a
    // sheet may lie over the page.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is not { Handled: false, Key: Key.Escape, KeyModifiers: KeyModifiers.None } || _log is not { } log)
            return;

        if (log.Writing is { } writing)
            writing.Cancel();
        else if (log is { ShowsAllDays: true, IsReading: false })
            log.CloseAllDays();
        else
            return;

        e.Handled = true;
    }
}
