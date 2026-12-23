// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The writing sheet (DESIGN §10): the words and tags of one entry while they
/// are being written, a new entry's or an old one's, or the words of one log
/// post, which has neither title nor tags. It holds its own copies, so nothing
/// is touched until they are saved.
/// </summary>
public abstract class WritingViewModel : ViewModelBase
{
    private string _title;
    private string _body;
    private string _tags;

    private protected WritingViewModel(string title, string body, string tags, SymbolsViewModel symbols)
    {
        Symbols = symbols;
        _title = title;
        _body = body;
        _tags = tags;
    }

    /// <summary>
    /// The day a log post belongs to, over its text, or null for an entry.
    /// </summary>
    public virtual string? LogDay => null;

    /// <summary>What the empty text box says.</summary>
    public string BodyHint => LogDay is null ? "What did you learn?" : "How was the day?";

    /// <summary>The symbol panel at the side.</summary>
    public SymbolsViewModel Symbols { get; }

    public string Title
    {
        get => _title;
        set
        {
            if (SetField(ref _title, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    public string Body
    {
        get => _body;
        set
        {
            if (SetField(ref _body, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    /// <summary>The tags as typed, on one line.</summary>
    public string Tags
    {
        get => _tags;
        set => SetField(ref _tags, value);
    }

    public bool CanSave => !Entry.IsBlank(Title, Body);

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    public abstract Task SaveAsync();

    public abstract void Cancel();
}
