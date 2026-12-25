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

public class GuideKeysShould
{
    private const KeyModifiers ControlShift = KeyModifiers.Control | KeyModifiers.Shift;

    [Theory]
    [InlineData(Key.S, KeyModifiers.Control, GuideTarget.Save)]
    [InlineData(Key.Enter, KeyModifiers.Control, GuideTarget.Save)]
    [InlineData(Key.Escape, KeyModifiers.None, GuideTarget.Cancel)]
    [InlineData(Key.B, KeyModifiers.Control, GuideTarget.Bold)]
    [InlineData(Key.C, ControlShift, GuideTarget.Constants)]
    public void LetAShortcutDoWhatItsButtonMay(Key key, KeyModifiers modifiers, GuideTarget button)
    {
        Assert.True(GoesThrough(key, modifiers, KeyboardPlace.InUse, button));
        Assert.False(GoesThrough(key, modifiers, KeyboardPlace.InUse, GuideTarget.EntryText));
    }

    [Theory]
    [InlineData(Key.N, KeyModifiers.Control)]
    [InlineData(Key.D3, KeyModifiers.Control)]
    [InlineData(Key.OemComma, KeyModifiers.Control)]
    [InlineData(Key.G, KeyModifiers.Control)]
    public void HoldTheWaysElsewhereBack(Key key, KeyModifiers modifiers) =>
        Assert.All(Enum.GetValues<KeyboardPlace>(),
            place => Assert.False(GoesThrough(key, modifiers, place, GuideTarget.EntryText)));

    [Theory]
    [InlineData(Key.A, KeyModifiers.None)]
    [InlineData(Key.Enter, KeyModifiers.None)]
    [InlineData(Key.V, KeyModifiers.Control)]
    [InlineData(Key.Z, KeyModifiers.Control)]
    // Alt Gr, which types $ and { on many keyboards.
    [InlineData(Key.D4, KeyModifiers.Control | KeyModifiers.Alt)]
    public void LetTextBeWrittenWhereItMayBe(Key key, KeyModifiers modifiers) =>
        Assert.True(GoesThrough(key, modifiers, KeyboardPlace.InUse, GuideTarget.EntryText));

    [Fact]
    public void AnswerWithTheKeysOnlyWhenItIsAskedFor()
    {
        Assert.True(GoesThrough(Key.D1, KeyModifiers.None, KeyboardPlace.Elsewhere, GuideTarget.Answer));
        // The key marked 1 on a French keyboard.
        Assert.True(GuideKeys.GoThrough(
            Key.D7, PhysicalKey.Digit1, KeyModifiers.None, KeyboardPlace.Elsewhere, [GuideTarget.Answer]));
        Assert.False(GoesThrough(Key.D1, KeyModifiers.None, KeyboardPlace.Elsewhere, GuideTarget.Reveal));
        Assert.False(GoesThrough(Key.Escape, KeyModifiers.None, KeyboardPlace.Elsewhere, GuideTarget.Answer));
    }

    // Nobody without a mouse may be stuck.
    [Fact]
    public void AlwaysLeaveTheWayToTheBoxOpen()
    {
        Assert.All(Enum.GetValues<KeyboardPlace>(), place =>
        {
            Assert.True(GoesThrough(Key.Tab, KeyModifiers.None, place));
            Assert.True(GoesThrough(Key.Tab, KeyModifiers.Shift, place));
            Assert.True(GoesThrough(Key.F1, KeyModifiers.None, place));
        });
        Assert.True(GoesThrough(Key.Enter, KeyModifiers.None, KeyboardPlace.Box));
        Assert.True(GoesThrough(Key.Space, KeyModifiers.None, KeyboardPlace.Box));
    }

    private static bool GoesThrough(Key key, KeyModifiers modifiers, KeyboardPlace place, params GuideTarget[] inUse) =>
        GuideKeys.GoThrough(key, PhysicalKey.None, modifiers, place, inUse);
}
