// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class SkyColoursShould
{
    public static TheoryData<string> Names => [.. Theme.All.Select(theme => theme.Name)];

    private static SkyColours At(string theme, int hour, int minute = 0) =>
        SkyColours.Of(Theme.Named(theme), SkyMoment.At(new TimeOnly(hour, minute)));

    // Every five minutes, so also on the way from one part of the day to the next.
    [Theory]
    [MemberData(nameof(Names))]
    public void KeepAllTextReadableAllDay(string name)
    {
        var theme = Theme.Named(name);
        for (var time = 0; time < 24 * 60; time += 5)
        {
            var colours = At(name, time / 60, time % 60);
            (string Text, string Behind)[] pairs =
            [
                (theme.Ink, colours.Top), (colours.Date, colours.Top),
                // The dates of the stones, and how long the diary is kept.
                (theme.Ink, colours.NearHill), (theme.Ink, colours.Path),
            ];

            Assert.All(pairs, pair => Assert.True(
                Colours.Contrast(pair.Text, pair.Behind) >= Colours.ReadableContrast,
                $"{pair.Text} on {pair.Behind} is only {Colours.Contrast(pair.Text, pair.Behind):0.00} at {time / 60}:{time % 60:00}."));
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void LookDifferentInEachPartOfTheDay(string name)
    {
        string[] skies = [.. new[] { 7, 13, 19, 1 }.Select(hour => At(name, hour)).Select(sky => sky.Top + sky.Bottom)];

        Assert.Equal(4, skies.Distinct().Count());
    }

    [Fact]
    public void BeDarkerAtNightInADarkTheme() =>
        Assert.True(Colours.Luminance(At("Forest", 1).Top) < Colours.Luminance(At("Forest", 13).Top));

    // As drawn before it was built.
    [Fact]
    public void MixTheThemeWithTheLight()
    {
        var day = At("Sage", 13);

        Assert.Equal(("#CAE5FA", "#F5FAFA", "#FFC93C"), (day.Top, day.Bottom, day.Light));
    }
}
