// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What Puff wears and whether it dances (DESIGN §10): the outfits as pictures, its birthday, and
/// whether it dresses for a day by itself. A page of the settings, where a
/// change is used at once.
/// </summary>
public sealed class WardrobeViewModel : ViewModelBase
{
    private readonly IThemeKeeper _themes;
    private readonly TimeProvider _clock;
    private readonly Action _finished;

    private string? _problem;

    internal WardrobeViewModel(IThemeKeeper themes, TimeProvider clock, Action finished)
    {
        _themes = themes;
        _clock = clock;
        _finished = finished;
    }

    public IReadOnlyList<Outfit> AnyTime => Outfit.AnyTime;

    public IReadOnlyList<Outfit> ForADay => Outfit.ForADay;

    // Two lists on screen and one choice: the list without it has none.

    /// <summary>What Puff wears now, if it is one for any time.</summary>
    public Outfit? WornAnyTime
    {
        get => AnyTime.Contains(Worn) ? Worn : null;
        // Bound to a list, which picks by setting and has nothing to say when
        // its choice is gone.
        set => Pick(value);
    }

    /// <summary>What Puff wears now, if it is one for a day.</summary>
    public Outfit? WornForADay
    {
        get => ForADay.Contains(Worn) ? Worn : null;
        set => Pick(value);
    }

    /// <summary>
    /// Why Puff wears something that nobody picked, and what comes after it, or
    /// null.
    /// </summary>
    public string? DressedForText
    {
        get
        {
            var today = Today();
            if (Wardrobe.DressedFor(today) is not { } occasion)
                return null;

            var day = occasion.Outfit == Outfit.Birthday ? "its birthday" : occasion.Outfit.Name;
            return $"Puff is dressed for {day} until {TimeText.DayBeside(occasion.Until, today)}. "
                + $"After that: {Wardrobe.Picked.Name}.";
        }
    }

    public bool DressesForTheDay
    {
        get => Wardrobe.DressesForTheDay;
        set => DressForTheDay(value);
    }

    /// <summary>Whether Puff dances at the end of a review.</summary>
    public bool PuffDances
    {
        get => _themes.PuffDances;
        set => LetDance(value);
    }

    /// <summary>Whether there is confetti with it. Without a dance there is none.</summary>
    public bool ThrowsConfetti
    {
        get => _themes.ThrowsConfetti;
        set => ThrowConfetti(value);
    }

    /// <summary>The months by name, after a first line for no birthday.</summary>
    public IReadOnlyList<string> Months { get; } =
        ["Not chosen", .. CultureInfo.InvariantCulture.DateTimeFormat.MonthNames.Take(12)];

    /// <summary>The month of Puff's birthday, from 1, or 0 for none.</summary>
    public int BirthdayMonth
    {
        get => Wardrobe.Birthday?.Month ?? 0;
        set => ChooseMonth(value);
    }

    public bool HasBirthday => Wardrobe.Birthday is not null;

    /// <summary>The days of that month.</summary>
    public IReadOnlyList<int> Days =>
        Wardrobe.Birthday is { } birthday ? [.. Enumerable.Range(1, YearlyDay.DaysIn(birthday.Month))] : [];

    public int? BirthdayDay
    {
        get => Wardrobe.Birthday?.Day;
        set => ChooseDay(value);
    }

    /// <summary>Why the latest choice was not remembered, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    private Wardrobe Wardrobe => _themes.Wardrobe;

    private Outfit Worn => Wardrobe.WornOn(Today());

    // Bound: each only awaits (ARCHITECTURE).
    private async void Pick(Outfit? outfit) => await PickAsync(outfit);

    private async void DressForTheDay(bool dresses) => await DressForTheDayAsync(dresses);

    private async void LetDance(bool dances) => await LetDanceAsync(dances);

    private async void ThrowConfetti(bool throws) => await ThrowConfettiAsync(throws);

    private async void ChooseMonth(int month) => await ChooseMonthAsync(month);

    private async void ChooseDay(int? day) => await ChooseDayAsync(day);

    public async Task PickAsync(Outfit? outfit)
    {
        if (outfit is not null && outfit != Worn)
            await UseAsync(Wardrobe.Pick(outfit, Today()));
    }

    public async Task DressForTheDayAsync(bool dresses)
    {
        if (dresses != Wardrobe.DressesForTheDay)
            await UseAsync(Wardrobe.DressingForTheDay(dresses));
    }

    public async Task LetDanceAsync(bool dances)
    {
        if (dances != PuffDances)
            await RememberAsync(_themes.LetPuffDanceAsync(dances), nameof(PuffDances));
    }

    public async Task ThrowConfettiAsync(bool throws)
    {
        if (throws != ThrowsConfetti)
            await RememberAsync(_themes.ThrowConfettiAsync(throws), nameof(ThrowsConfetti));
    }

    /// <summary>Another month keeps the day, as far as it has that many.</summary>
    public async Task ChooseMonthAsync(int month)
    {
        // A list without a choice says -1.
        if (month < 0 || month == BirthdayMonth)
            return;

        await UseAsync(Wardrobe.WithBirthday(
            month == 0 ? null : new YearlyDay(month, Math.Min(BirthdayDay ?? 1, YearlyDay.DaysIn(month))), Today()));
    }

    public async Task ChooseDayAsync(int? day)
    {
        if (day is { } chosen && Wardrobe.Birthday is { } birthday && chosen != birthday.Day)
            await UseAsync(Wardrobe.WithBirthday(new YearlyDay(birthday.Month, chosen), Today()));
    }

    public void Close() => _finished();

    private async Task UseAsync(Wardrobe wardrobe)
    {
        var before = Wardrobe.Birthday;
        var keeping = _themes.UseAsync(wardrobe);

        OnPropertyChanged(nameof(WornForADay));
        OnPropertyChanged(nameof(DressedForText));
        OnPropertyChanged(nameof(DressesForTheDay));
        // New days would take the choice away from the list that has them.
        if (before?.Month != wardrobe.Birthday?.Month)
        {
            OnPropertyChanged(nameof(BirthdayMonth));
            OnPropertyChanged(nameof(HasBirthday));
            OnPropertyChanged(nameof(Days));
        }
        OnPropertyChanged(nameof(BirthdayDay));
        await RememberAsync(keeping, nameof(WornAnyTime));
    }

    // It is in use before it is kept, so the change is announced first.
    private async Task RememberAsync(Task keeping, string changed)
    {
        OnPropertyChanged(changed);
        try
        {
            await keeping;
            Problem = null;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"Your choice couldn't be remembered. {e.Message}";
        }
    }

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
}
