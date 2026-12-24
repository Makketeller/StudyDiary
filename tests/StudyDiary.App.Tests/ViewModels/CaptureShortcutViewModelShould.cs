// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class CaptureShortcutViewModelShould
{
    private static readonly ShortcutKeys Suggested = ShortcutKeys.Suggested;
    private static readonly ShortcutKeys Other = new("J", Control: true, Alt: true);

    private readonly FakeCaptureShortcut _system = new();

    [Fact]
    public async Task OfferToTurnItOnWhileThereIsNoShortcut()
    {
        var shortcut = await AShortcut();

        Assert.True(shortcut.IsOff);
        Assert.False(shortcut.IsOn);
        Assert.False(shortcut.IsAsking);
    }

    [Fact]
    public async Task ShowTheKeysInUse()
    {
        _system.Keys = Other;

        var shortcut = await AShortcut();

        Assert.True(shortcut.IsOn);
        Assert.False(shortcut.IsOff);
        Assert.Equal(Other, shortcut.Keys);
    }

    [Fact]
    public async Task TurnItOnWithOneClick()
    {
        var shortcut = await AShortcut();

        await shortcut.TurnOnAsync();

        Assert.Equal(Suggested, _system.Keys);
        Assert.True(shortcut.IsOn);
    }

    [Fact]
    public async Task AskForOtherKeysWhenTheSuggestedOnesAreTaken()
    {
        _system.Taken.Add(Suggested);
        var shortcut = await AShortcut();

        await shortcut.TurnOnAsync();

        Assert.Null(_system.Keys);
        Assert.True(shortcut.IsAsking);
        Assert.Equal(
            "Something else on this computer uses Ctrl + Alt + N. Press other keys.", shortcut.Message);
    }

    [Fact]
    public async Task UseTheKeysThatArePressed()
    {
        _system.Keys = Suggested;
        var shortcut = await AShortcut();
        shortcut.Ask();

        await shortcut.PressAsync(Other);

        Assert.Equal(Other, _system.Keys);
        Assert.Equal(Other, shortcut.Keys);
        Assert.True(shortcut.IsOn);
    }

    [Fact]
    public async Task KeepAskingWhenThePressedKeysAreTaken()
    {
        _system.Keys = Suggested;
        _system.Taken.Add(Other);
        var shortcut = await AShortcut();
        shortcut.Ask();

        await shortcut.PressAsync(Other);

        Assert.Equal(Suggested, _system.Keys);
        Assert.True(shortcut.IsAsking);
        Assert.NotNull(shortcut.Message);
    }

    [Fact]
    public async Task KeepAskingWhenThePressedKeysAreNeededForTyping()
    {
        var shortcut = await AShortcut();
        shortcut.Ask();

        await shortcut.PressAsync(new ShortcutKeys("N", Shift: true));

        Assert.Null(_system.Keys);
        Assert.True(shortcut.IsAsking);
        Assert.StartsWith("Hold down two of Ctrl, Alt and Shift", shortcut.Message);
    }

    [Fact]
    public async Task KeepTheKeysThereAreWhenTheyArePressedAgain()
    {
        _system.Keys = Other;
        // As the system would say of the app's own shortcut on Windows.
        _system.Taken.Add(Other);
        var shortcut = await AShortcut();
        shortcut.Ask();

        await shortcut.PressAsync(Other);

        Assert.True(shortcut.IsOn);
        Assert.Null(shortcut.Message);
    }

    [Fact]
    public async Task TakeNoKeysWhileNotAsking()
    {
        var shortcut = await AShortcut();

        await shortcut.PressAsync(Other);

        Assert.Null(_system.Keys);
    }

    [Fact]
    public async Task GoBackToHowItWasWhenAskingIsCancelled()
    {
        _system.Keys = Suggested;
        var shortcut = await AShortcut();
        shortcut.Ask();
        await shortcut.PressAsync(new ShortcutKeys("N"));

        shortcut.StopAsking();

        Assert.True(shortcut.IsOn);
        Assert.Null(shortcut.Message);
    }

    [Fact]
    public async Task TurnItOff()
    {
        _system.Keys = Suggested;
        var shortcut = await AShortcut();

        await shortcut.TurnOffAsync();

        Assert.Null(_system.Keys);
        Assert.True(shortcut.IsOff);
    }

    [Fact]
    public async Task SayWhatWentWrongAndStayAsItWas()
    {
        var shortcut = await AShortcut();
        _system.Failure = new IOException("No such schema.");

        await shortcut.TurnOnAsync();

        Assert.Equal("The shortcut couldn't be set. No such schema.", shortcut.Message);
        Assert.True(shortcut.IsOff);
    }

    [Fact]
    public async Task StillOfferToTurnItOnWhenItCouldNotBeLookedUp()
    {
        _system.Failure = new IOException("No such schema.");

        var shortcut = await AShortcut();

        Assert.Equal("The shortcut couldn't be looked up. No such schema.", shortcut.Message);
        Assert.True(shortcut.IsOff);
    }

    [Fact]
    public async Task GiveOnlyTheCommandWhereTheAppCannotSetIt()
    {
        var shortcut = new CaptureShortcutViewModel(
            new FakeCaptureShortcut { CommandToSetByHand = "StudyDiary --capture" }, () => { });

        await shortcut.LoadAsync();

        Assert.True(shortcut.IsSetByHand);
        Assert.False(shortcut.IsOff);
        Assert.False(shortcut.IsOn);
        Assert.Equal("StudyDiary --capture", shortcut.CommandToSetByHand);
    }

    [Fact]
    public async Task AnnounceWhatShowsAsThingsChange()
    {
        var shortcut = await AShortcut();
        var announced = new List<string?>();
        shortcut.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await shortcut.TurnOnAsync();

        Assert.Contains(nameof(CaptureShortcutViewModel.IsOff), announced);
        Assert.Contains(nameof(CaptureShortcutViewModel.IsOn), announced);
        Assert.Contains(nameof(CaptureShortcutViewModel.Keys), announced);
    }

    private async Task<CaptureShortcutViewModel> AShortcut()
    {
        var shortcut = new CaptureShortcutViewModel(_system, () => { });
        await shortcut.LoadAsync();
        return shortcut;
    }
}
