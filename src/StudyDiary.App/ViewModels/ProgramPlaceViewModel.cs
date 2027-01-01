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
/// version, on a welcome before anything else, and in the settings at any time
/// (DESIGN §10).
/// </summary>
public sealed class ProgramPlaceViewModel : ViewModelBase
{
    private readonly IProgramPlace _place;
    private readonly IAppMenu? _menu;
    private readonly IFilePicker _files;
    private readonly Func<bool> _hasUnsavedWords;

    // The two questions are asked as one, or a first start would have two.
    private readonly bool _offersTheMenuToo;

    private readonly bool _isNewHere;
    private readonly bool _replacesAnother;

    private bool _isAsked;
    private string? _problem;
    private bool _isMoving;

    /// <param name="menu">Null where the app can't put itself in one.</param>
    /// <param name="hasUnsavedWords">
    /// Whether something is written that closing the app would lose.
    /// </param>
    /// <param name="isNewHere">True for someone who has written nothing yet.</param>
    internal ProgramPlaceViewModel(
        IProgramPlace place, IAppMenu? menu, IFilePicker files, Func<bool> hasUnsavedWords, bool isNewHere)
    {
        _place = place;
        _menu = menu;
        _files = files;
        _hasUnsavedWords = hasUnsavedWords;
        _isNewHere = isNewHere;
        _isAsked = place.IsToBeOffered;
        _offersTheMenuToo = menu?.IsToBeOffered == true;
        _replacesAnother = place.IsTakenIn(place.UsualFolder);
    }

    // The welcome

    /// <summary>True until the welcome's question is answered.</summary>
    public bool IsAsked
    {
        get => _isAsked;
        private set => SetField(ref _isAsked, value);
    }

    public string Heading => _isNewHere ? "Welcome to Inse" : $"Welcome to Inse {_place.Version}";

    public string Question => _replacesAnother
        ? "This is a new version. Shall it replace the old one?"
        : $"First, let's find Inse a good place on your computer. Right now it's in {FolderInWords}, "
            + "where it's easily lost.";

    public string MoveText => _replacesAnother ? "Replace the old version" : "Put it with my other apps";

    public string MoveDetail => (_replacesAnother, MenuWithInse) switch
    {
        (true, { } menu) => $"You'll find the new one in your {menu}",
        (true, null) => "The new one goes where the old one was",
        (false, { } menu) => $"You'll find it in your {menu}",
        (false, null) => $"It goes to {_place.UsualFolder}",
    };

    public string UsualFolder => _place.UsualFolder;

    public string ChooseDetail => _replacesAnother
        ? "You pick the folder, and the old version stays where it is"
        : "You pick where Inse goes";

    /// <summary>What happens next, for someone who wonders if it is safe to press.</summary>
    public string Reassurance =>
        "When it moves, Inse closes and opens again by itself in a few seconds."
        + (_isNewHere ? "" : " Everything you have written stays as it is.")
        + (_isNewHere || _replacesAnother ? "" : " If you still have an older Inse somewhere, you can throw that file away afterwards.");

    // The menu that has it once it has moved, or null.
    private string? MenuWithInse => _offersTheMenuToo || _menu is { HasApp: true } ? _menu!.Name : null;

    // Only its name: a whole path says little to most people. A disk has none.
    private string FolderInWords =>
        Path.GetDirectoryName(_place.Program) is var folder && Path.GetFileName(folder) is { Length: > 0 } name
            ? $"the folder “{name}”"
            : $"the disk {folder}";

    public async void Accept() => await AcceptAsync();

    // When it goes wrong the question stays, to try again.
    public async Task AcceptAsync() => Problem = await MoveAsync(_place.UsualFolder);

    public async void Decline() => await DeclineAsync();

    public async Task DeclineAsync()
    {
        IsAsked = false;
        Problem = null;
        // Nothing is lost when it isn't kept: the question comes once more.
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

    /// <summary>Why it was not moved, or null. The welcome says it too.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    public async void MoveToStandardFolder() => await MoveToStandardFolderAsync();

    public async Task MoveToStandardFolderAsync() =>
        Problem = await MoveAsync(_place.StandardFolder);

    public async void ChooseFolder() => await ChooseFolderAsync();

    public async Task ChooseFolderAsync()
    {
        if (await _files.ChooseFolderAsync("Choose where Inse's file goes") is not { } folder)
            return;

        Problem = _place.IsIn(folder)
            ? "Inse is in that folder already."
            : await MoveAsync(folder);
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
    private async Task<string?> MoveAsync(string folder)
    {
        if (IsMoving)
            return null;
        if (_hasUnsavedWords())
            return "Something you wrote isn't saved yet. Save it first, or clear it: Inse closes for a moment when it moves.";

        Problem = null;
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

        if (IsAsked && _offersTheMenuToo)
            await AddToMenuAsync();
        _place.Close();
        return null;
    }

    // The entry starts this file, and the new one mends that as it opens. If
    // it can't be added, the question about the menu alone comes at the next start.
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
}
