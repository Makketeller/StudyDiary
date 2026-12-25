// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace StudyDiary.App.Views;

/// <summary>Puts the keyboard where the next action is.</summary>
internal static class FocusOnce
{
    /// <summary>
    /// Once the control is on screen: one that has only just been shown
    /// cannot take the focus before the next layout.
    /// </summary>
    /// <param name="how">
    /// <see cref="NavigationMethod.Tab"/> after a key, which draws the ring that
    /// says where the keyboard is.
    /// </param>
    public static void Shown(InputElement control, NavigationMethod how = NavigationMethod.Unspecified) =>
        Shown(() => control, how);

    /// <summary>The same, for a control that is only made by that layout.</summary>
    public static void Shown(Func<InputElement?> control, NavigationMethod how = NavigationMethod.Unspecified) =>
        Dispatcher.UIThread.Post(() => control()?.Focus(how), DispatcherPriority.Input);

    /// <summary>
    /// A question about deleting starts on the answer that keeps, and gives the
    /// keyboard back to the list once it is answered.
    /// </summary>
    public static void WhileAsking(Control question, InputElement keep, ListBox list) =>
        question.PropertyChanged += (_, e) =>
        {
            if (e.Property != Visual.IsVisibleProperty)
                return;

            if (question.IsVisible)
                Shown(keep, NavigationMethod.Tab);
            else
                ChosenRow(list);
        };

    /// <summary>The row of a list that is chosen, when the list is on screen.</summary>
    public static void ChosenRow(ListBox list) =>
        Shown(
            () => list.IsEffectivelyVisible ? list.ContainerFromIndex(Math.Max(list.SelectedIndex, 0)) : null,
            NavigationMethod.Tab);
}
