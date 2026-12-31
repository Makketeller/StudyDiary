// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class ProgramPlaceViewModelShould
{
    private readonly FakeProgramPlace _place = new();
    private readonly FakeAppMenu _menu = new() { HasApp = true };
    private readonly FakeFilePicker _files = new();

    private bool _hasUnsavedWords;

    [Fact]
    public void AskWithBothPlacesNamed()
    {
        var offer = AViewModel();

        Assert.True(offer.IsOffered);
        Assert.Contains("a folder where it can stay?", offer.Message);
        Assert.Contains("from /downloads/Inse to /standard ", offer.Message);
    }

    [Fact]
    public void SayThatItTakesThePlaceOfAnother()
    {
        _place.Taken.Add("/standard");

        Assert.Contains("in place of the Inse that is there?", AViewModel().Message);
    }

    [Fact]
    public void SayNothingWhenThereIsNothingToAsk()
    {
        _place.IsToBeOffered = false;

        var offer = AViewModel();

        Assert.False(offer.IsOffered);
        Assert.Null(offer.Message);
    }

    [Fact]
    public async Task MoveToTheUsualFolderAndCloseOnYes()
    {
        _place.UsualFolder = "/chosen";

        await AViewModel().AcceptAsync();

        Assert.Equal("/chosen", _place.MovedTo);
        Assert.True(_place.IsClosed);
    }

    [Fact]
    public async Task NotAskAgainAfterANo()
    {
        var offer = AViewModel();

        await offer.DeclineAsync();

        Assert.True(_place.IsAnswered);
        Assert.Null(offer.Message);
        Assert.Null(_place.MovedTo);
    }

    // A first start would ask twice otherwise, about the menu and about this.
    [Fact]
    public async Task AddTheAppToTheMenuInTheSameQuestion()
    {
        _menu.HasApp = false;
        var offer = AViewModel();
        Assert.Contains("add it to your app menu", offer.Message);

        await offer.AcceptAsync();

        Assert.True(_menu.HasApp);
        Assert.True(_menu.IsAnswered);
    }

    [Fact]
    public async Task LeaveTheMenuAloneWhenItWasAskedAboutBefore()
    {
        _menu.HasApp = false;
        await _menu.RememberAnswerAsync();
        var offer = AViewModel();
        Assert.DoesNotContain("menu", offer.Message);

        await offer.AcceptAsync();

        Assert.False(_menu.HasApp);
    }

    [Fact]
    public async Task MoveAlsoWhenTheMenuSaysNo()
    {
        _menu.HasApp = false;
        _menu.Failure = new UnauthorizedAccessException();

        await AViewModel().AcceptAsync();

        Assert.True(_place.IsClosed);
    }

    [Fact]
    public async Task StayOpenAndStillOfferWhenItCouldNotMove()
    {
        _place.Failure = new IOException("The disk is full.");
        var offer = AViewModel();

        await offer.AcceptAsync();

        Assert.False(_place.IsClosed);
        Assert.False(offer.IsMoving);
        Assert.True(offer.IsOffered);
        Assert.Equal("Inse couldn't be moved to /standard. The disk is full.", offer.Message);
    }

    // Windows says no more than this about a program that is running.
    [Fact]
    public async Task SuggestThatTheOtherOneIsOpenWhenItCouldNotBeReplaced()
    {
        _place.Taken.Add("/standard");
        _place.Failure = new UnauthorizedAccessException("Access is denied.");
        var offer = AViewModel();

        await offer.AcceptAsync();

        Assert.EndsWith("close it and try again.", offer.Message);
    }

    [Fact]
    public async Task NotCloseOverUnsavedWords()
    {
        _hasUnsavedWords = true;
        var offer = AViewModel();

        await offer.MoveToStandardFolderAsync();

        Assert.Null(_place.MovedTo);
        Assert.Contains("isn't saved yet", offer.Problem);
    }

    [Fact]
    public async Task MoveToAFolderTheUserChooses()
    {
        _files.Choice = "/mine";

        await AViewModel().ChooseFolderAsync();

        Assert.Equal("/mine", _place.MovedTo);
        Assert.True(_place.IsClosed);
    }

    [Fact]
    public async Task DoNothingWhenNoFolderIsChosen()
    {
        await AViewModel().ChooseFolderAsync();

        Assert.False(_place.IsClosed);
    }

    [Fact]
    public async Task SayThatItIsInTheChosenFolderAlready()
    {
        _files.Choice = "/downloads";
        var settings = AViewModel();

        await settings.ChooseFolderAsync();

        Assert.Equal("Inse is in that folder already.", settings.Problem);
        Assert.False(_place.IsClosed);
    }

    [Fact]
    public async Task MoveOnceWhenPressedTwice()
    {
        var offer = AViewModel();
        var moves = 0;
        _place.WhileMoving = () =>
        {
            moves++;
            Assert.True(offer.IsMoving);
            offer.Accept();
        };

        await offer.AcceptAsync();

        Assert.Equal(1, moves);
    }

    private ProgramPlaceViewModel AViewModel() => new(_place, _menu, _files, () => _hasUnsavedWords);
}
