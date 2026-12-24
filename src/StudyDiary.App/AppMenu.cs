// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App;

/// <summary>Keeps Fledge in the app menu for those who asked for it.</summary>
internal sealed class AppMenu(IAppMenuEntry entry, AppSettings settings) : IAppMenu
{
    public string Name => entry.MenuName;

    public bool HasFledge => entry.Exists;

    // Without settings the app can't know whether it has offered.
    public bool IsToBeOffered =>
        !settings.HasAnsweredAppMenuOffer && !settings.CouldNotBeRead && !entry.Exists;

    public void Add() => entry.Write();

    public void Remove() => entry.Remove();

    public Task RememberAnswerAsync() => settings.RememberAppMenuOfferWasAnsweredAsync();

    /// <summary>
    /// Mends an entry that starts another file than the one running: the
    /// program was moved, or a new version was downloaded. Nobody asked for
    /// this, so nothing is said when it fails.
    /// </summary>
    public void FollowProgram()
    {
        try
        {
            if (entry.Exists && !entry.IsRight)
                entry.Write();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
