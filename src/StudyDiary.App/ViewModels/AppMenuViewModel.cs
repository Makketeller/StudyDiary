// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Inse in the app menu: offered once above the diary, and a switch in the
/// settings after that (DESIGN §10).
/// </summary>
public sealed class AppMenuViewModel : ViewModelBase
{
    private readonly IAppMenu _menu;

    private string? _message;
    private bool _isOffered;
    private string? _problem;

    /// <param name="isOfferedElsewhere">
    /// True while another question above the diary offers it too.
    /// </param>
    internal AppMenuViewModel(IAppMenu menu, bool isOfferedElsewhere = false)
    {
        _menu = menu;
        _isOffered = menu.IsToBeOffered && !isOfferedElsewhere;
        _message = _isOffered
            ? $"Would you like Inse in your {menu.Name}? Then it opens like your other apps, whatever folder its file is in."
            : null;
    }

    // Above the diary

    /// <summary>The offer, or what became of it, or null for nothing to say.</summary>
    public string? Message
    {
        get => _message;
        private set => SetField(ref _message, value);
    }

    /// <summary>True until the offer is answered.</summary>
    public bool IsOffered
    {
        get => _isOffered;
        private set => SetField(ref _isOffered, value);
    }

    public async void Accept() => await AcceptAsync();

    public async Task AcceptAsync()
    {
        if (!await SetAsync(true))
        {
            // Still offered, to try again.
            Message = Problem;
            return;
        }

        IsOffered = false;
        Message = $"Inse is in your {_menu.Name} now. You can keep its file in any folder: if you move it, open it there once, "
            + $"and the {_menu.Name} finds it again. You can take it out in Settings.";
    }

    public async void Decline() => await DeclineAsync();

    public async Task DeclineAsync()
    {
        CloseMessage();
        await RememberAnswerAsync();
    }

    public void CloseMessage()
    {
        IsOffered = false;
        Message = null;
    }

    // In the settings

    public string SwitchText => $"Show Inse in your {_menu.Name}";

    public bool IsIn
    {
        get => _menu.HasApp;
        // Bound to the check box: like a bound method it only starts the work
        // (ARCHITECTURE).
        set => Set(value);
    }

    /// <summary>Why the menu is as it was, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    private async void Set(bool isIn)
    {
        if (await SetAsync(isIn))
            CloseMessage();
    }

    /// <returns>False when the system said no.</returns>
    public async Task<bool> SetAsync(bool isIn)
    {
        try
        {
            if (isIn)
                _menu.Add();
            else
                _menu.Remove();
            Problem = null;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = isIn
                ? $"Inse couldn't be added to your {_menu.Name}. {e.Message}"
                : $"Inse couldn't be taken out of your {_menu.Name}. {e.Message}";
            // The check box has already changed, and hears that it was not so
            // only after its own change is done.
            await Task.Yield();
            OnPropertyChanged(nameof(IsIn));
            return false;
        }

        OnPropertyChanged(nameof(IsIn));
        await RememberAnswerAsync();
        return true;
    }

    // Nothing is lost when it isn't kept: the offer comes once more.
    private async Task RememberAnswerAsync()
    {
        try
        {
            await _menu.RememberAnswerAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
