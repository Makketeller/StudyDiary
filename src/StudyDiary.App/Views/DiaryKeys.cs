// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input;

namespace StudyDiary.App.Views;

/// <summary>
/// The keys of the diary's pages. Together, so that no two pages use one key
/// for different things without it being seen here.
/// </summary>
internal static class DiaryKeys
{
    private const KeyModifiers CtrlShift = KeyModifiers.Control | KeyModifiers.Shift;

    // From any page
    public static readonly KeyGesture NewEntry = Ctrl(Key.N);
    public static readonly KeyGesture WriteInLog = new(Key.N, CtrlShift);
    public static readonly KeyGesture AddPaper = Ctrl(Key.O);
    public static readonly KeyGesture QuickCapture = new(Key.Q, CtrlShift);
    public static readonly KeyGesture Review = Ctrl(Key.R);
    public static readonly KeyGesture Practice = Ctrl(Key.P);
    public static readonly KeyGesture Find = Ctrl(Key.F);
    public static readonly KeyGesture Settings = Ctrl(Key.OemComma);

    // On an entry or a paper
    public static readonly KeyGesture Edit = Ctrl(Key.E);
    public static readonly KeyGesture Delete = new(Key.Delete);

    // On an entry, and over the list of them
    public static readonly KeyGesture Tag = Ctrl(Key.T);
    public static readonly KeyGesture AddSource = new(Key.S, CtrlShift);
    public static readonly KeyGesture Back = new(Key.Left, KeyModifiers.Alt);
    public static readonly KeyGesture Filter = new(Key.F, CtrlShift);
    public static readonly KeyGesture ReviewThese = new(Key.R, CtrlShift);

    // On a paper
    public static readonly KeyGesture CopyBibTeX = Ctrl(Key.C);
    public static readonly KeyGesture OpenElsewhere = new(Key.O, CtrlShift);
    public static readonly KeyGesture WriteFromPaper = new(Key.W, CtrlShift);

    // On "Look back"
    public static readonly KeyGesture EarlierDay = Ctrl(Key.Left);
    public static readonly KeyGesture LaterDay = Ctrl(Key.Right);
    public static readonly KeyGesture AnotherDay = Ctrl(Key.D);

    private static KeyGesture Ctrl(Key key) => new(key, KeyModifiers.Control);

    /// <summary>Says on a button which key does the same.</summary>
    /// <param name="more">What else is worth knowing before it is pressed, on lines of its own.</param>
    public static void Tell(Control button, string name, KeyGesture gesture, string? more = null) =>
        ToolTip.SetTip(button, $"{name} ({Written(gesture)})" + (more is null ? "" : $"\n{more}"));

    internal static string Written(KeyGesture gesture) => gesture.Key switch
    {
        >= Key.D1 and <= Key.D9 => $"Ctrl+{gesture.Key - Key.D0}",
        Key.OemComma => "Ctrl+,",
        _ => gesture.ToString(),
    };
}
