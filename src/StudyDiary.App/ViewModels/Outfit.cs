// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Something Puff can wear (DESIGN §10). What it looks like is in
/// <c>outfits.txt</c>, under the same key.
/// </summary>
/// <param name="Key">What it is remembered by, which never changes.</param>
/// <param name="Name">Short, to stand under its picture.</param>
/// <param name="About">A few words more: what it is, or when it goes on.</param>
public sealed record Outfit(string Key, string Name, string About)
{
    /// <summary>Puff as it is.</summary>
    public static Outfit None { get; } = new("none", "Just Puff", "Feathers are enough");

    public static IReadOnlyList<Outfit> AnyTime { get; } =
    [
        None,
        new("woollyHat", "Woolly hat", "With a scarf, for cold mornings"),
        new("headphones", "Headphones", "Music on, world off"),
        new("cap", "Cap", "And sunglasses. The tuft comes out at the front"),
        new("hoodie", "Hoodie", "For the late evenings"),
        new("strawHat", "Straw hat", "Revising in the garden"),
        new("graduationCap", "Graduation", "For everyone on the way there"),
        new("waistcoat", "Waistcoat", "Has views on your footnotes"),
        new("labCoat", "Lab coat", "Safety first, says the physicist"),
        new("detective", "Detective", "Made for the magnifying glass"),
        new("beret", "Beret", "For the drawings in your answers"),
        new("spaceSuit", "Space suit", "For the really big questions"),
        new("wizard", "Wizard", "For subjects that feel like magic"),
    ];

    // Above the list they are in: static fields are set from the top down.
    public static Outfit NewYear { get; } = new("newYear", "New Year", "31 December");
    public static Outfit Valentine { get; } = new("valentine", "Valentine's", "14 February");
    public static Outfit Easter { get; } = new("easter", "Easter", "Easter Sunday");
    public static Outfit Midsummer { get; } = new("midsummer", "Midsummer", "The Friday between 19 and 25 June");
    public static Outfit Halloween { get; } = new("halloween", "Halloween", "31 October");
    public static Outfit Lucia { get; } = new("lucia", "Lucia", "13 December");
    public static Outfit Christmas { get; } = new("christmas", "Christmas", "24 December");
    public static Outfit Birthday { get; } = new("birthday", "Birthday", "The day you choose below");

    public static IReadOnlyList<Outfit> ForADay { get; } =
        [NewYear, Valentine, Easter, Midsummer, Halloween, Lucia, Christmas, Birthday];

    /// <summary>The outfit with this key, or none, as for one from a later version.</summary>
    public static Outfit Of(string? key) => AnyTime.Concat(ForADay).FirstOrDefault(outfit => outfit.Key == key) ?? None;
}
