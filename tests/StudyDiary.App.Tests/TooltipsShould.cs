// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Interactivity;
using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class TooltipsShould
{
    static TooltipsShould() => Tooltips.KeepClearOfTheMouse();

    // Avalonia opens a tooltip above when there is no room below, but moves it
    // down by the same offset, so any offset lies over the button there.
    [Fact]
    public void LieOverNoPartOfAButton()
    {
        var button = new Button();

        button.RaiseEvent(new CancelRoutedEventArgs(ToolTip.ToolTipOpeningEvent));

        Assert.Equal(PlacementMode.Bottom, ToolTip.GetPlacement(button));
        Assert.Equal(0, ToolTip.GetVerticalOffset(button));
    }

    [Fact]
    public void OpenBesideTheMouseOverAPage()
    {
        var page = new Border();

        page.RaiseEvent(new CancelRoutedEventArgs(ToolTip.ToolTipOpeningEvent));

        Assert.Equal(PlacementMode.Pointer, ToolTip.GetPlacement(page));
        Assert.True(ToolTip.GetHorizontalOffset(page) > 0);
    }
}
