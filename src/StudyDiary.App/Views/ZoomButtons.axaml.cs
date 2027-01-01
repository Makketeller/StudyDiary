// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Automation;
using Avalonia.Controls;

namespace StudyDiary.App.Views;

/// <summary>
/// Smaller, how large it is now, and larger. A click on the number goes back
/// to 100%.
/// </summary>
public partial class ZoomButtons : UserControl
{
    private string _what = "Text";
    private string? _held;

    public ZoomButtons()
    {
        InitializeComponent();
        Label();
    }

    /// <summary>What gets larger, such as "Question".</summary>
    public string What
    {
        get => _what;
        set
        {
            _what = value;
            Label();
        }
    }

    /// <summary>
    /// The key to hold down with +, − and 0, such as "Ctrl", or null where only
    /// the mouse wheel does it.
    /// </summary>
    public string? Held
    {
        get => _held;
        set
        {
            _held = value;
            Label();
        }
    }

    private void Label()
    {
        Say(SmallerButton, $"{What} smaller", "−");
        Say(ResetButton, $"{What} at 100%", "0");
        Say(LargerButton, $"{What} larger", "+");

        void Say(Button button, string does, string key)
        {
            ToolTip.SetTip(button, Held is null ? $"{does} (Ctrl+mouse wheel)" : $"{does} ({Held}+{key})");
            AutomationProperties.SetName(button, does);
        }
    }
}
