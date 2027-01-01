// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace StudyDiary.App.Views;

/// <summary>
/// A list of pictures in rows, where a choice changes the app at once. The list
/// would choose what a sideways arrow passes, but not what the other two do. All
/// four only pass, and Enter chooses.
/// </summary>
internal static class PassingArrows
{
    public static void AddTo(ListBox list) =>
        list.AddHandler(InputElement.KeyDownEvent, (_, e) => Pass(list, e), RoutingStrategies.Tunnel);

    private static void Pass(ListBox list, KeyEventArgs e)
    {
        if (e is not { Key: Key.Left or Key.Right, KeyModifiers: KeyModifiers.None, Source: ListBoxItem from })
            return;

        var next = list.IndexFromContainer(from) + (e.Key == Key.Right ? 1 : -1);
        list.ContainerFromIndex(next)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }
}
