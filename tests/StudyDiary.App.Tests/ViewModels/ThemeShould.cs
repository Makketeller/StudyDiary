// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class ThemeShould
{
    // And for what is seen but not read.
    private const double VisibleContrast = 3;

    public static TheoryData<string> Names => [.. Theme.All.Select(theme => theme.Name)];

    [Theory]
    [MemberData(nameof(Names))]
    public void KeepAllItsTextReadable(string name)
    {
        var theme = Theme.Named(name);
        string[] backgrounds = [theme.Page, theme.Side, theme.Card, theme.Soft];
        string[] texts = [theme.Ink, theme.Muted, theme.Accent];

        Assert.All(
            from background in backgrounds from text in texts select (text, background),
            pair => Assert.True(
                Colours.Contrast(pair.text, pair.background) >= Colours.ReadableContrast,
                $"{pair.text} on {pair.background} is only {Colours.Contrast(pair.text, pair.background):0.00}."));
        Assert.True(Colours.Contrast(theme.OnAccent, theme.Accent) >= Colours.ReadableContrast);

        // Code lies on Side, and on Soft while it is selected.
        string[] codeBackgrounds = [theme.Side, theme.Soft];
        string[] code = [theme.Code.Keyword, theme.Code.Text, theme.Code.Number];
        Assert.All(
            from background in codeBackgrounds from text in code select (text, background),
            pair => Assert.True(
                Colours.Contrast(pair.text, pair.background) >= Colours.ReadableContrast,
                $"{pair.text} on {pair.background} is only {Colours.Contrast(pair.text, pair.background):0.00}."));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void KeepTheRingOfTheGuidesInSight(string name)
    {
        var theme = Theme.Named(name);
        string[] backgrounds = [theme.Page, theme.Side, theme.Card, theme.Soft];

        Assert.All(backgrounds, background => Assert.True(
            Colours.Contrast(theme.Ring, background) >= VisibleContrast,
            $"{theme.Ring} on {background} is only {Colours.Contrast(theme.Ring, background):0.00}."));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void BeAsDarkOrLightAsItSays(string name)
    {
        var theme = Theme.Named(name);

        Assert.Equal(theme.IsDark, Colours.Luminance(theme.Page) < Colours.Luminance(theme.Ink));
    }

    [Fact]
    public void ComeInEightDarkAndEightLight()
    {
        Assert.Equal(8, Theme.All.Count(theme => theme.IsDark));
        Assert.Equal(8, Theme.All.Count(theme => !theme.IsDark));
    }

    // The name is what settings.json holds.
    [Fact]
    public void HaveANameOfItsOwn() =>
        Assert.Equal(Theme.All.Count, Theme.All.Select(theme => theme.Name).Distinct().Count());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A theme from a later version")]
    public void BeSageWhenNoneIsKnownByTheName(string? name)
    {
        Assert.Equal("Sage", Theme.Named(name).Name);
        Assert.Contains(Theme.Default, Theme.All);
    }

    [Fact]
    public void ComeWithTheLightOnesFirst()
    {
        var isDark = Theme.All.Select(theme => theme.IsDark).ToList();

        Assert.Equal(isDark.Order(), isDark);
    }
}
