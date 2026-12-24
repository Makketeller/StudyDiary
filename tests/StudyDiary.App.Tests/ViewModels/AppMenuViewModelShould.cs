// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class AppMenuViewModelShould
{
    private readonly FakeAppMenu _menu = new();

    [Fact]
    public void OfferToAddFledgeAndNotDoItUnasked()
    {
        var appMenu = new AppMenuViewModel(_menu);

        Assert.True(appMenu.IsOffered);
        Assert.Contains("app menu", appMenu.Message);
        Assert.False(_menu.HasFledge);
    }

    [Fact]
    public void SayNothingWhenFledgeIsAlreadyIn()
    {
        _menu.HasFledge = true;

        var appMenu = new AppMenuViewModel(_menu);

        Assert.False(appMenu.IsOffered);
        Assert.Null(appMenu.Message);
        Assert.True(appMenu.IsIn);
    }

    [Fact]
    public async Task AddFledgeWhenTheOfferIsAccepted()
    {
        var appMenu = new AppMenuViewModel(_menu);

        await appMenu.AcceptAsync();

        Assert.True(_menu.HasFledge);
        Assert.True(appMenu.IsIn);
        Assert.False(appMenu.IsOffered);
        Assert.Contains("Settings", appMenu.Message);

        appMenu.CloseMessage();
        Assert.Null(appMenu.Message);
    }

    [Fact]
    public async Task NotAskAgainOnceDeclined()
    {
        var appMenu = new AppMenuViewModel(_menu);

        await appMenu.DeclineAsync();

        Assert.False(_menu.HasFledge);
        Assert.Null(appMenu.Message);
        Assert.Null(new AppMenuViewModel(_menu).Message);
    }

    [Fact]
    public async Task NotAskAgainWhenItWasTakenOutInTheSettings()
    {
        var appMenu = new AppMenuViewModel(_menu);
        await appMenu.SetAsync(true);

        await appMenu.SetAsync(false);

        Assert.False(_menu.HasFledge);
        Assert.False(new AppMenuViewModel(_menu).IsOffered);
    }

    [Fact]
    public async Task SayWhyFledgeCouldNotBeAddedAndLetTheUserTryAgain()
    {
        _menu.Failure = new UnauthorizedAccessException("Access is denied.");
        var appMenu = new AppMenuViewModel(_menu);

        await appMenu.AcceptAsync();

        Assert.Equal("Fledge couldn't be added to your app menu. Access is denied.", appMenu.Message);
        Assert.True(appMenu.IsOffered);

        _menu.Failure = null;
        await appMenu.AcceptAsync();
        Assert.True(appMenu.IsIn);
        Assert.Null(appMenu.Problem);
    }

    [Fact]
    public async Task PutTheCheckBoxBackWhenFledgeCouldNotBeTakenOut()
    {
        _menu.HasFledge = true;
        _menu.Failure = new IOException("The disk is read-only.");
        var appMenu = new AppMenuViewModel(_menu);
        var announced = new List<string?>();
        appMenu.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        // The check box passes over what is said while it is being changed, so
        // it has to be said once the window's thread is free again.
        var thread = new BusyThread();
        var setting = thread.Do(() => appMenu.SetAsync(false));
        Assert.DoesNotContain(nameof(AppMenuViewModel.IsIn), announced);
        thread.FinishWhatWaits();
        await setting;

        Assert.True(appMenu.IsIn);
        Assert.Contains(nameof(AppMenuViewModel.IsIn), announced);
        Assert.Equal("Fledge couldn't be taken out of your app menu. The disk is read-only.", appMenu.Problem);
    }

    [Fact]
    public async Task AddFledgeAlsoWhenTheAnswerCannotBeRemembered()
    {
        _menu.MemoryFailure = new IOException("The disk is full.");
        var appMenu = new AppMenuViewModel(_menu);

        await appMenu.AcceptAsync();

        Assert.True(appMenu.IsIn);
        Assert.False(appMenu.IsOffered);
    }

    // Keeps what comes after an await until it is told to go on.
    private sealed class BusyThread : SynchronizationContext
    {
        private readonly Queue<Action> _waiting = [];

        public override void Post(SendOrPostCallback d, object? state) => _waiting.Enqueue(() => d(state));

        public Task Do(Func<Task> work)
        {
            var usual = Current;
            SetSynchronizationContext(this);
            try
            {
                return work();
            }
            finally
            {
                SetSynchronizationContext(usual);
            }
        }

        public void FinishWhatWaits()
        {
            while (_waiting.TryDequeue(out var next))
                next();
        }
    }
}
