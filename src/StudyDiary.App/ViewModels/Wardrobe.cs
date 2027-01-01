// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What Puff wears and when (DESIGN §10). Each change makes a new one, which
/// <see cref="IThemeKeeper"/> puts on and remembers.
/// </summary>
public sealed record Wardrobe
{
    /// <summary>What was picked last.</summary>
    public Outfit Picked { get; init; } = Outfit.None;

    /// <summary>
    /// When it was picked, or null where that no longer matters. One picked
    /// since a holiday's days began is worn through them.
    /// </summary>
    public DateOnly? PickedOn { get; init; }

    public YearlyDay? Birthday { get; init; }

    /// <summary>Whether Puff dresses for holidays and its birthday by itself.</summary>
    public bool DressesForTheDay { get; init; } = true;

    public Outfit WornOn(DateOnly today) => DressedFor(today)?.Outfit ?? Picked;

    /// <summary>The occasion whose outfit Puff has put on by itself, or null.</summary>
    public Occasion? DressedFor(DateOnly today) =>
        DressesForTheDay && Occasion.On(today, Birthday) is { } occasion && !(PickedOn >= occasion.From)
            ? occasion
            : null;

    public Wardrobe Pick(Outfit outfit, DateOnly today) => this with { Picked = outfit, PickedOn = today };

    // Turned on, or given its day today, Puff changes at once, whatever was
    // picked before. Otherwise nothing would happen, and it would look broken.

    public Wardrobe WithBirthday(YearlyDay? birthday, DateOnly today) => this with
    {
        Birthday = birthday,
        PickedOn = Occasion.On(today, birthday)?.Outfit == Outfit.Birthday ? null : PickedOn,
    };

    public Wardrobe DressingForTheDay(bool dresses) => this with { DressesForTheDay = dresses, PickedOn = null };
}
