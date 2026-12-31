// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Moving Inse's file to a folder where it can stay: asked once by each new
/// version, above the diary, and in the settings at any time (DESIGN §10).
/// </summary>
public sealed class ProgramPlaceViewModel : ViewModelBase
{
    private readonly IProgramPlace _place;
    private readonly IAppMenu? _menu;
    private readonly IFilePicker _files;
    private readonly Func<bool> _hasUnsavedWords;

    // The two questions are asked as one, or a first start would have two.
    private readonly bool _offersTheMenuToo;

    private string? _message;
    private bool _isOffered;
    private string? _problem;
    private bool _isMoving;

    /// <param name="menu">Null where the app can't put itself in one.</param>
    /// <param name="hasUnsavedWords">
    /// Whether something is written that closing the app would lose.
    /// </param>
    internal ProgramPlaceViewModel(
        IProgramPlace place, IAppMenu? menu, IFilePicker files, Func<bool> hasUnsavedWords)
    {
        _place = place;
        _menu = menu;
        _files = files;
        _hasUnsavedWords = hasUnsavedWords;
        _isOffered = place.IsToBeOffered;
        _offersTheMenuToo = menu?.IsToBeOffered == true;
        _message = _isOffered ? Offer() : null;
    }

    // Above the diary

    /// <summary>The offer, or why it couldn't be done, or null for nothing to say.</summary>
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
        if (await MoveAsync(_place.UsualFolder, _offersTheMenuToo) is { } problem)
            // Still offered, to try again.
            Message = problem;
    }

    public async void Decline() => await DeclineAsync();

    public async Task DeclineAsync()
    {
        IsOffered = false;
        Message = null;
        // Nothing is lost when it isn't kept: the offer comes once more.
        try
        {
            await _place.RememberAnswerAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    // In the settings

    public string WhereItIs => $"Inse's own file is {_place.Program}";

    public string StandardFolder => _place.StandardFolder;

    public bool IsElsewhereThanStandard => !_place.IsIn(_place.StandardFolder);

    /// <summary>Why it was not moved, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    public async void MoveToStandardFolder() => await MoveToStandardFolderAsync();

    public async Task MoveToStandardFolderAsync() =>
        Problem = await MoveAsync(_place.StandardFolder, toTheMenuToo: false);

    public async void ChooseFolder() => await ChooseFolderAsync();

    public async Task ChooseFolderAsync()
    {
        if (await _files.ChooseFolderAsync("Choose where Inse's file goes") is not { } folder)
            return;

        Problem = _place.IsIn(folder)
            ? "Inse is in that folder already."
            : await MoveAsync(folder, toTheMenuToo: false);
    }

    /// <summary>
    /// True from the moment it moves until the app has closed. What is written
    /// into the diary meanwhile could be lost.
    /// </summary>
    public bool IsMoving
    {
        get => _isMoving;
        private set => SetField(ref _isMoving, value);
    }

    /// <returns>What went wrong, or null when the app is closing.</returns>
    private async Task<string?> MoveAsync(string folder, bool toTheMenuToo)
    {
        if (IsMoving)
            return null;
        if (_hasUnsavedWords())
            return "Something you wrote isn't saved yet. Save it first, or clear it: Inse closes for a moment when it moves.";

        IsMoving = true;
        try
        {
            await _place.MoveToAsync(folder);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            IsMoving = false;
            var hint = e is UnauthorizedAccessException && _place.IsTakenIn(folder) ? " If the Inse in that folder is open, close it and try again." : "";
            return $"Inse couldn't be moved to {folder}. {e.Message}{hint}";
        }

        if (toTheMenuToo)
            await AddToMenuAsync();
        _place.Close();
        return null;
    }

    // The entry starts this file, and the new one mends that as it opens. If
    // it can't be added, the offer of the menu alone comes at the next start.
    private async Task AddToMenuAsync()
    {
        try
        {
            _menu!.Add();
            await _menu.RememberAnswerAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    private string Offer()
    {
        var where = _place.IsTakenIn(_place.UsualFolder)
            ? "its usual folder, in place of the Inse that is there"
            : "a folder where it can stay";
        var andTheMenu = _offersTheMenuToo ? $", and add it to your {_menu!.Name}" : "";
        return $"Would you like to move this Inse ({_place.Version}) to {where}{andTheMenu}?\n"
            + $"It goes from {_place.Program} to {_place.UsualFolder} and opens again. Your diary stays as it is.";
    }
}
