// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One colour theme: a name and nine colours, and nothing else (DESIGN §10).
/// Themes are data, so adding one is adding a line to <see cref="All"/>.
/// The colours are text, as "#RRGGBB", which keeps Avalonia out of here.
/// </summary>
/// <param name="Page">Behind everything.</param>
/// <param name="Side">The navigation, and whatever stands back from the page.</param>
/// <param name="Line">Borders and dividers.</param>
/// <param name="Ink">Text.</param>
/// <param name="Muted">Text that matters less, such as a date.</param>
/// <param name="Accent">The main button, and tags.</param>
/// <param name="OnAccent">Text on <paramref name="Accent"/>.</param>
/// <param name="Soft">Behind what is chosen, and behind tags.</param>
/// <param name="Card">Whatever lies on top of the page, such as a sheet.</param>
public sealed record Theme(
    string Name,
    bool IsDark,
    string Page,
    string Side,
    string Line,
    string Ink,
    string Muted,
    string Accent,
    string OnAccent,
    string Soft,
    string Card)
{
    public CodeColours Code => IsDark ? CodeColours.OnDark : CodeColours.OnLight;

    /// <summary>
    /// The ring around what a guide says to press. The same orange in every
    /// light theme and in every dark one, because an accent of the theme's own
    /// would not stand out from the buttons that have it.
    /// </summary>
    public string Ring => IsDark ? "#FF8A3D" : "#C2571A";

    /// <summary>The theme of a new diary (DESIGN §10).</summary>
    public static Theme Default { get; } = new(
        "Sage", IsDark: false, "#F6FAF8", "#E8F1ED", "#D2DFDA", "#15211E", "#50625C", "#0B6B57", "#FFFFFF", "#D6EAE3", "#FFFFFF");

    /// <summary>Every theme in the order of the picker, light ones first.</summary>
    public static IReadOnlyList<Theme> All { get; } =
    [
        Default,
        new("Daylight", IsDark: false, "#FFFFFF", "#F4F6F9", "#E0E5EC", "#161B24", "#596476", "#2458D3", "#FFFFFF", "#E9EFFC", "#FFFFFF"),
        new("Dune", IsDark: false, "#FBF7EC", "#F3ECDA", "#E0D6BE", "#2A2416", "#6A5F47", "#865010", "#FFFFFF", "#F1E0BD", "#FFFDF6"),
        new("Blossom", IsDark: false, "#FDF7FA", "#F7EAF1", "#E8D3DF", "#2A1A23", "#6E5664", "#A62B6B", "#FFFFFF", "#F6DCE8", "#FFFFFF"),
        new("Lagoon", IsDark: false, "#F4FAFC", "#E3F1F6", "#C9E0E9", "#10222B", "#4C636F", "#066A8A", "#FFFFFF", "#CFE8F1", "#FFFFFF"),
        new("Lavender", IsDark: false, "#FAF8FE", "#EFEBFA", "#DBD4EF", "#1F1A30", "#5F5779", "#5F42B8", "#FFFFFF", "#E2DAF7", "#FFFFFF"),
        new("Peach", IsDark: false, "#FFF8F4", "#FBEBE2", "#EDD5C8", "#2C1C15", "#705A4F", "#A83A18", "#FFFFFF", "#FADACB", "#FFFFFF"),
        new("Paper", IsDark: false, "#FFFFFF", "#F2F2F2", "#D9D9D9", "#111111", "#595959", "#111111", "#FFFFFF", "#E4E4E4", "#FFFFFF"),
        new("Forest", IsDark: true, "#0F1816", "#15211E", "#273733", "#E6EEEB", "#98ABA5", "#7CD3BB", "#06251D", "#1B302A", "#1A2825"),
        new("Midnight", IsDark: true, "#0F1420", "#151B2A", "#29324A", "#E6EAF5", "#9AA5C0", "#8DB0FF", "#0C1838", "#1D2947", "#1A2133"),
        new("Graphite", IsDark: true, "#17171A", "#1F1F23", "#35353B", "#F1F0EE", "#A9A8AE", "#F2B84B", "#2A1C00", "#3A3020", "#26262B"),
        new("Aubergine", IsDark: true, "#1A131D", "#231A27", "#3B2E41", "#F1E9F3", "#B3A3B8", "#E5A0D0", "#38102C", "#3B2438", "#291F2E"),
        new("Ocean", IsDark: true, "#0A1820", "#0F212B", "#213A47", "#E3EFF4", "#93AAB6", "#5CC8E8", "#03222D", "#13313E", "#142A35"),
        new("Moss", IsDark: true, "#14170E", "#1C2014", "#343A26", "#EDF0E2", "#A7AD94", "#BFD46A", "#1E2605", "#2C331A", "#22271A"),
        new("Ember", IsDark: true, "#1B1312", "#251A18", "#40302C", "#F5EAE7", "#B8A29C", "#FF9B7D", "#3B1206", "#43251D", "#2C201D"),
        new("Ink", IsDark: true, "#000000", "#0D0D0D", "#333333", "#FFFFFF", "#B0B0B0", "#FFFFFF", "#000000", "#262626", "#141414"),
    ];

    /// <summary>
    /// The theme with this name, or the default for one this version does
    /// not have, such as from a newer version's settings.
    /// </summary>
    public static Theme Named(string? name) =>
        All.FirstOrDefault(theme => theme.Name == name) ?? Default;
}
