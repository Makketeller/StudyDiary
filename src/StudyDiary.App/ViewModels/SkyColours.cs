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
/// The colours of memory lane at one moment: the theme's own, with the light
/// of the time of day on them. So every theme has a morning and a night, and
/// text stays readable on all of it. Colours are text, as in <see cref="Theme"/>.
/// </summary>
/// <param name="Top">The sky behind the heading.</param>
/// <param name="Bottom">The sky behind the hills.</param>
/// <param name="FarHill">The hill furthest away, and so the palest.</param>
/// <param name="Light">The sun, or the moon.</param>
/// <param name="Glow">Around it.</param>
/// <param name="Face">The lines of its face.</param>
/// <param name="Date">Text on the sky that matters less than the heading.</param>
public sealed record SkyColours(
    string Top, string Bottom,
    string FarHill, string MiddleHill, string NearHill,
    string Path, string Stone,
    string Light, string Glow, string Face,
    string Cloud, string Star,
    string Date)
{
    private const string White = "#FFFFFF";

    // What the time of day adds: a colour, and how much of it.
    private sealed record Hue(string Top, double OfTop, string Bottom, double OfBottom);

    private sealed record PartOfDay(Hue OnLight, Hue OnDark, string OnHills, string Light, string Glow);

    private static readonly PartOfDay Morning = new(
        new("#FFDCCB", 0.65, "#FFD29A", 0.75), new("#2B3560", 0.55, "#8A5348", 0.55), "#F0A878", "#FFB84F", "#FFD58A");

    private static readonly PartOfDay Day = new(
        new("#BFE0FA", 0.8, "#F4FAFF", 0.3), new("#1D4E70", 0.6, "#38708A", 0.5), "#7FB8D8", "#FFC93C", "#FFE089");

    private static readonly PartOfDay Evening = new(
        new("#D9C8F0", 0.8, "#FFBE98", 0.8), new("#35265A", 0.65, "#96503A", 0.5), "#C07A6A", "#FF9455", "#FFBE8A");

    // Pale in a light theme, where the text is dark.
    private static readonly PartOfDay Night = new(
        new("#A9B6E2", 0.85, "#D3D8F2", 0.8), new("#0A1024", 0.6, "#22315C", 0.6), "#4A5A94", "#FFF1BF", White);

    public static SkyColours Of(Theme theme, SkyMoment moment)
    {
        ArgumentNullException.ThrowIfNull(theme);

        var page = Rgb.Of(theme.Page);
        var isDark = theme.IsDark;

        var top = Now(part => page.Towards(HueOf(part).Top, HueOf(part).OfTop));
        var bottom = Now(part => page.Towards(HueOf(part).Bottom, HueOf(part).OfBottom));
        var path = isDark ? Rgb.Of("#3B3320").Towards(theme.Ink, 0.12) : Rgb.Of("#FFF3D3").Towards(White, 0.15);

        return new(
            top.ToString(), bottom.ToString(),
            Hill(0.55, moreAir: 0.1), Hill(1), Hill(1.7),
            path.ToString(), path.Towards(theme.Ink, 0.32).ToString(),
            Now(part => Rgb.Of(part.Light).Towards(theme.Page, isDark ? 0.12 : 0)).ToString(),
            Now(part => Rgb.Of(part.Glow)).ToString(),
            moment.IsMoonUp ? "#8A7440" : "#7A4A1E",
            top.Towards(White, isDark ? 0.16 : 0.75).ToString(),
            isDark ? "#FFE9B0" : White,
            Rgb.Of(theme.Muted).Towards(theme.Ink, 0.45).ToString());

        Hue HueOf(PartOfDay part) => isDark ? part.OnDark : part.OnLight;

        // The nearer a hill is, the more it has of the theme's own colour.
        string Hill(double nearness, double moreAir = 0) => Now(part => page
            .Towards(theme.Accent, (isDark ? 0.1 : 0.18) * nearness)
            .Towards(part.OnHills, (isDark ? 0.1 : 0.16) + moreAir)).ToString();

        Rgb Now(Func<PartOfDay, Rgb> colour) =>
            colour(Morning) * moment.Morning + colour(Day) * moment.Day
            + colour(Evening) * moment.Evening + colour(Night) * moment.Night;
    }

    private readonly record struct Rgb(double Red, double Green, double Blue)
    {
        // From "#RRGGBB".
        public static Rgb Of(string colour)
        {
            return new(Channel(1), Channel(3), Channel(5));

            double Channel(int start) =>
                byte.Parse(colour.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        public Rgb Towards(string other, double part) => this * (1 - part) + Of(other) * part;

        public static Rgb operator +(Rgb one, Rgb other) =>
            new(one.Red + other.Red, one.Green + other.Green, one.Blue + other.Blue);

        public static Rgb operator *(Rgb colour, double part) =>
            new(colour.Red * part, colour.Green * part, colour.Blue * part);

        public override string ToString() =>
            $"#{(byte)Math.Round(Red):X2}{(byte)Math.Round(Green):X2}{(byte)Math.Round(Blue):X2}";
    }
}
