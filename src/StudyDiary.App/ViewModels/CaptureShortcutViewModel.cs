// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The keys that open quick capture from any program: which they are, and
/// changing them by pressing others (DESIGN §9).
/// </summary>
public sealed class CaptureShortcutViewModel : ViewModelBase
{
    private readonly ICaptureShortcut _shortcut;
    private readonly Action _finished;

    private ShortcutKeys? _keys;
    private string? _message;
    private bool _isLoaded;
    private bool _isAsking;
    private bool _isBusy;

    internal CaptureShortcutViewModel(ICaptureShortcut shortcut, Action finished)
    {
        _shortcut = shortcut;
        _finished = finished;
    }

    /// <summary>The keys in use, or null for none.</summary>
    public ShortcutKeys? Keys
    {
        get => _keys;
        private set
        {
            if (SetField(ref _keys, value))
                AnnounceWhatShows();
        }
    }

    public ShortcutKeys Suggested => ShortcutKeys.Suggested;

    public string UseSuggestedText => $"Use {Suggested}";

    /// <summary>True while other keys are asked for than the suggested ones, which are then one press away.</summary>
    public bool CanGoBackToSuggested => IsAsking && Keys is not null && Keys != Suggested;

    /// <summary>What went wrong or what to do instead, or null.</summary>
    public string? Message
    {
        get => _message;
        private set => SetField(ref _message, value);
    }

    public string? CommandToSetByHand => _shortcut.CommandToSetByHand;

    // Exactly one of these four, once it is known how things stand.

    public bool IsSetByHand => CommandToSetByHand is not null;

    public bool HasNone => _isLoaded && !IsSetByHand && !IsAsking && Keys is null;

    public bool HasKeys => !IsSetByHand && !IsAsking && Keys is not null;

    /// <summary>True when nothing is known to open quick capture, for a line that offers it.</summary>
    public bool LacksKeys => IsSetByHand || (_isLoaded && Keys is null);

    /// <summary>True while the next keys pressed become the shortcut.</summary>
    public bool IsAsking
    {
        get => _isAsking;
        private set
        {
            if (SetField(ref _isAsking, value))
                AnnounceWhatShows();
        }
    }

    /// <summary>Looks up how things stand.</summary>
    public async Task LoadAsync()
    {
        if (IsSetByHand)
            return;

        await TryAsync("The shortcut couldn't be looked up.",
            async () => Keys = await _shortcut.FindAsync());
        _isLoaded = true;
        AnnounceWhatShows();
    }

    // Each void method is what a button is bound to: it only awaits
    // (ARCHITECTURE).

    public async void UseSuggested() => await UseSuggestedAsync();

    /// <summary>With the suggested keys, or by asking for others when they are taken.</summary>
    public Task UseSuggestedAsync() => UseAsync(Suggested);

    public void Ask()
    {
        Message = null;
        IsAsking = true;
    }

    public void StopAsking()
    {
        Message = null;
        IsAsking = false;
    }

    public async void Press(ShortcutKeys keys) => await PressAsync(keys);

    /// <summary>Uses the keys that were pressed, or says why it can't.</summary>
    public async Task PressAsync(ShortcutKeys keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (!IsAsking)
            return;

        if (keys == Keys)
            StopAsking();
        else if (!keys.CanBeSet)
            Message = "Hold down two of Ctrl, Alt and Shift, and press a letter, a digit or an F key.";
        else
            await UseAsync(keys);
    }

    public async void Remove() => await RemoveAsync();

    public Task RemoveAsync() => TryAsync("The shortcut couldn't be removed.", async () =>
    {
        await _shortcut.RemoveAsync();
        Keys = null;
    });

    public void Close() => _finished();

    private Task UseAsync(ShortcutKeys keys) => TryAsync("The shortcut couldn't be set.", async () =>
    {
        if (await _shortcut.IsTakenAsync(keys))
        {
            IsAsking = true;
            Message = $"Something else on this computer uses {keys}. Press other keys.";
            return;
        }

        await _shortcut.SetAsync(keys);
        Keys = keys;
        IsAsking = false;
    });

    // One thing at a time: keys held down are reported again and again.
    private async Task TryAsync(string whatFailed, Func<Task> action)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        Message = null;
        try
        {
            await action();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Message = $"{whatFailed} {e.Message}";
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void AnnounceWhatShows()
    {
        OnPropertyChanged(nameof(HasNone));
        OnPropertyChanged(nameof(HasKeys));
        OnPropertyChanged(nameof(LacksKeys));
        OnPropertyChanged(nameof(CanGoBackToSuggested));
    }
}
