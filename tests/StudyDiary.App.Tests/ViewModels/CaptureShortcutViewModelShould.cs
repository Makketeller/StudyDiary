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
    public async Task OfferTheSuggestedKeysWhileThereAreNone()
    {
        var shortcut = await AShortcut();

        Assert.True(shortcut.HasNone);
        Assert.False(shortcut.HasKeys);
        Assert.False(shortcut.IsAsking);
        Assert.True(shortcut.LacksKeys);
    }

    [Fact]
    public async Task ShowTheKeysInUse()
    {
        _system.Keys = Other;

        var shortcut = await AShortcut();

        Assert.True(shortcut.HasKeys);
        Assert.False(shortcut.HasNone);
        Assert.Equal(Other, shortcut.Keys);
        Assert.False(shortcut.LacksKeys);
    }

    [Fact]
    public void SayNothingBeforeItIsLookedUp()
    {
        var shortcut = new CaptureShortcutViewModel(_system, () => { });

        Assert.False(shortcut.LacksKeys);
        Assert.False(shortcut.HasKeys);
    }

    [Fact]
    public async Task UseTheSuggestedKeysWithOneClick()
    {
        var shortcut = await AShortcut();

        await shortcut.UseSuggestedAsync();

        Assert.Equal(Suggested, _system.Keys);
        Assert.True(shortcut.HasKeys);
    }

    [Fact]
    public async Task AskForOtherKeysWhenTheSuggestedOnesAreTaken()
    {
        _system.Taken.Add(Suggested);
        var shortcut = await AShortcut();

        await shortcut.UseSuggestedAsync();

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
        Assert.True(shortcut.HasKeys);
    }

    [Fact]
    public async Task GoBackToTheSuggestedKeysWithOneClick()
    {
        _system.Keys = Other;
        var shortcut = await AShortcut();
        Assert.False(shortcut.CanGoBackToSuggested);
        shortcut.Ask();
        Assert.True(shortcut.CanGoBackToSuggested);

        await shortcut.UseSuggestedAsync();

        Assert.Equal(Suggested, _system.Keys);
        Assert.False(shortcut.IsAsking);
        Assert.False(shortcut.CanGoBackToSuggested);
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

        Assert.True(shortcut.HasKeys);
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

        Assert.True(shortcut.HasKeys);
        Assert.Null(shortcut.Message);
    }

    [Fact]
    public async Task RemoveTheKeys()
    {
        _system.Keys = Suggested;
        var shortcut = await AShortcut();

        await shortcut.RemoveAsync();

        Assert.Null(_system.Keys);
        Assert.True(shortcut.HasNone);
    }

    [Fact]
    public async Task SayWhatWentWrongAndStayAsItWas()
    {
        var shortcut = await AShortcut();
        _system.Failure = new IOException("No such schema.");

        await shortcut.UseSuggestedAsync();

        Assert.Equal("The shortcut couldn't be set. No such schema.", shortcut.Message);
        Assert.True(shortcut.HasNone);
    }

    [Fact]
    public async Task StillOfferKeysWhenItCouldNotBeLookedUp()
    {
        _system.Failure = new IOException("No such schema.");

        var shortcut = await AShortcut();

        Assert.Equal("The shortcut couldn't be looked up. No such schema.", shortcut.Message);
        Assert.True(shortcut.HasNone);
    }

    [Fact]
    public async Task GiveOnlyTheCommandWhereTheAppCannotSetIt()
    {
        var shortcut = new CaptureShortcutViewModel(
            new FakeCaptureShortcut { CommandToSetByHand = "Inse --capture" }, () => { });

        await shortcut.LoadAsync();

        Assert.True(shortcut.IsSetByHand);
        Assert.False(shortcut.HasNone);
        Assert.False(shortcut.HasKeys);
        Assert.True(shortcut.LacksKeys);
        Assert.Equal("Inse --capture", shortcut.CommandToSetByHand);
    }

    [Fact]
    public async Task AnnounceWhatShowsAsThingsChange()
    {
        var shortcut = await AShortcut();
        var announced = new List<string?>();
        shortcut.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await shortcut.UseSuggestedAsync();

        Assert.Contains(nameof(CaptureShortcutViewModel.HasNone), announced);
        Assert.Contains(nameof(CaptureShortcutViewModel.HasKeys), announced);
        Assert.Contains(nameof(CaptureShortcutViewModel.Keys), announced);
    }

    private async Task<CaptureShortcutViewModel> AShortcut()
    {
        var shortcut = new CaptureShortcutViewModel(_system, () => { });
        await shortcut.LoadAsync();
        return shortcut;
    }
}
