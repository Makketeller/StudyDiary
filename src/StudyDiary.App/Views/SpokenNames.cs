// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace StudyDiary.App.Views;

/// <summary>
/// What a screen reader calls a button or a row. Avalonia finds the name itself
/// where there is a single text. Where there is more, such as an icon and a text
/// in a panel, it reads out the name of the class: "Avalonia.Controls.StackPanel".
/// </summary>
internal static class SpokenNames
{
    /// <summary>For every button and row in the app, as <see cref="Tooltips"/> does.</summary>
    public static void ComeFromTheText()
    {
        Control.LoadedEvent.AddClassHandler<Button>((button, _) => Name(button));
        Control.LoadedEvent.AddClassHandler<ListBoxItem>((row, _) => Name(row));
    }

    // Pointing at the text, and not copying it, keeps the name right when the
    // text changes, or when a list uses a row again for another entry.
    private static void Name(ContentControl control)
    {
        if (control.Content is null or string
            || control.IsSet(AutomationProperties.NameProperty)
            || control.IsSet(AutomationProperties.LabeledByProperty))
            return;

        if (MainText(control) is { } text)
            AutomationProperties.SetLabeledBy(control, text);
    }

    // The muted ones say something more, such as a date, and may come first.
    private static TextBlock? MainText(ContentControl control)
    {
        var texts = control.GetLogicalDescendants().OfType<TextBlock>().ToList();
        return texts.Find(text => !text.Classes.Contains("muted")) ?? texts.FirstOrDefault();
    }
}
