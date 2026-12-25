// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class GraphColoursShould
{
    public static TheoryData<string> Themes() => [.. Theme.All.Select(theme => theme.Name)];

    // Whoever sees no hues reads the height by how light it is.
    [Theory]
    [MemberData(nameof(Themes))]
    public void GoSteadilyFromLightToDarkOrBack(string name)
    {
        var (theme, colours) = Of(name);
        foreach (var ramp in new[] { colours.OneSide, colours.Strength })
        {
            var light = ramp.Select(Lightness).ToList();
            Assert.All(light.Zip(light.Skip(1)), pair => Assert.True(theme.IsDark ? pair.Second >= pair.First - 0.003 : pair.Second <= pair.First + 0.003));
            Assert.True(Math.Abs(light[0] - light[^1]) > 0.45);
        }
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void HaveTheirPalestInTheMiddleOfTwoSides(string name)
    {
        var (theme, colours) = Of(name);
        var card = Lightness(Colour(theme.Card));
        var away = colours.TwoSides.Select(colour => Math.Abs(Lightness(colour) - card)).ToList();

        Assert.InRange(away.IndexOf(away.Min()), 120, 135);
        Assert.True(away[0] > 0.35 && away[^1] > 0.35);
        // Blue below, orange above.
        Assert.True((colours.TwoSides[0] & 0xFF) > (colours.TwoSides[0] >> 16 & 0xFF));
        Assert.True((colours.TwoSides[^1] & 0xFF) < (colours.TwoSides[^1] >> 16 & 0xFF));
    }

    // A thin line in the palest of them has to be seen.
    [Theory]
    [MemberData(nameof(Themes))]
    public void KeepWeakVectorsVisible(string name)
    {
        var (theme, colours) = Of(name);

        Assert.True(Math.Abs(Lightness(colours.Strength[0]) - Lightness(Colour(theme.Card))) > 0.14);
    }

    [Fact]
    public void StayGreyInAThemeWithoutColours()
    {
        var colour = Of("Paper").Colours.OneSide[128];

        Assert.Equal((colour & 0xFF, colour & 0xFF), (colour >> 8 & 0xFF, colour >> 16 & 0xFF));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0.5, 128)]
    [InlineData(7, 255)]
    public void EndWithTheirLastColour(double part, int index)
    {
        var colours = Of("Sage").Colours.OneSide;

        Assert.Equal(colours[index], GraphColours.At(colours, part));
    }

    private static (Theme Theme, GraphColours Colours) Of(string name)
    {
        var theme = Theme.Named(name);
        return (theme, new(Colour(theme.Accent), Colour(theme.Card)));
    }

    private static uint Colour(string text) => 0xFF000000 | uint.Parse(text[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    // How light it looks, from 0 to 1, as CIE has it.
    private static double Lightness(uint colour)
    {
        var luminance = 0.2126 * Linear(colour >> 16) + 0.7152 * Linear(colour >> 8) + 0.0722 * Linear(colour);
        return luminance > 0.008856 ? 1.16 * Math.Cbrt(luminance) - 0.16 : 9.033 * luminance;

        static double Linear(uint channel) =>
            (channel & 0xFF) / 255.0 is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
