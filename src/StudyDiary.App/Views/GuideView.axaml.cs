// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;

namespace StudyDiary.App.Views;

public partial class GuideView : UserControl
{
    public GuideView()
    {
        InitializeComponent();
    }

    /// <summary>A line around it for a moment, for someone who clicked beside it.</summary>
    internal bool IsCalled
    {
        set => Frame.Classes.Set("called", value);
    }

    /// <summary>A button to go on by, where the diary can't show what the step asks for.</summary>
    internal bool OffersAWayOn
    {
        set => WayOnButton.IsVisible = value;
    }

    /// <summary>
    /// Takes the keyboard to the button that goes on. Only when asked: the box
    /// never takes it from where someone is writing.
    /// </summary>
    public void TakeFocus() =>
        new[] { NextButton, WayOnButton, StopButton }.FirstOrDefault(button => button.IsEffectivelyVisible)?.Focus(
            Avalonia.Input.NavigationMethod.Tab);
}
