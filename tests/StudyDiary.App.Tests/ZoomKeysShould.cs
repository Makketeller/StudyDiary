// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Input;
using StudyDiary.App.ViewModels;
using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class ZoomKeysShould
{
    private readonly ZoomViewModel _zoom = new("page", keeper: null);

    [Theory]
    [InlineData(Key.OemPlus, KeyModifiers.Control, 110)]
    [InlineData(Key.OemPlus, KeyModifiers.Control | KeyModifiers.Shift, 110)]
    [InlineData(Key.Add, KeyModifiers.Control, 110)]
    [InlineData(Key.OemMinus, KeyModifiers.Control, 90)]
    [InlineData(Key.Subtract, KeyModifiers.Control, 90)]
    public void DoWhatABrowserDoes(Key key, KeyModifiers held, int percent)
    {
        Assert.True(Press(key, held));

        Assert.Equal(percent, _zoom.Percent);
    }

    [Fact]
    public void GoBackByThePlaceOfTheKeyToo()
    {
        _zoom.Larger();

        // As on a French keyboard.
        Assert.True(ZoomKeys.Do(
            new KeyEventArgs { Key = Key.Oem3, PhysicalKey = PhysicalKey.Digit0, KeyModifiers = KeyModifiers.Control },
            KeyModifiers.Control, _zoom));

        Assert.Equal(100, _zoom.Percent);
    }

    // AltGr is Ctrl and Alt together, and types signs.
    [Theory]
    [InlineData(Key.OemPlus, KeyModifiers.None)]
    [InlineData(Key.OemPlus, KeyModifiers.Alt)]
    [InlineData(Key.OemPlus, KeyModifiers.Control | KeyModifiers.Alt)]
    [InlineData(Key.P, KeyModifiers.Control)]
    public void LeaveOtherKeysAlone(Key key, KeyModifiers held)
    {
        Assert.False(Press(key, held));

        Assert.Equal(100, _zoom.Percent);
    }

    private bool Press(Key key, KeyModifiers held) =>
        ZoomKeys.Do(new KeyEventArgs { Key = key, KeyModifiers = held }, KeyModifiers.Control, _zoom);
}
