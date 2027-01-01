// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Finds a tag by typing, where there are many to press. The filter and the
/// start of free practice each have one over their tags.
/// </summary>
public sealed class TagFinder : ViewModelBase
{
    // So few are seen at a glance.
    private const int Few = 8;

    private IReadOnlyList<IOfferedTag> _all = [];
    private IReadOnlyList<IOfferedTag> _shown = [];
    private string _words = "";

    /// <summary>What was typed: any part of a tag's name, with or without the #.</summary>
    public string Words
    {
        get => _words;
        set
        {
            if (SetField(ref _words, value ?? ""))
                Find();
        }
    }

    /// <summary>
    /// The tags with that in their name, and those in use, which must not get
    /// out of sight. Every tag while nothing is typed.
    /// </summary>
    public IReadOnlyList<IOfferedTag> Shown
    {
        get => _shown;
        private set => SetField(ref _shown, value);
    }

    /// <summary>True when there are enough tags to look among.</summary>
    public bool IsNeeded => _all.Count > Few;

    public bool FoundNothing => Asked.Length > 0 && !_all.Any(IsFound);

    internal void Offer(IReadOnlyList<IOfferedTag> tags)
    {
        _all = tags;
        OnPropertyChanged(nameof(IsNeeded));
        Find();
    }

    /// <summary>
    /// Presses the tag that fits best, one that begins with what was typed
    /// before one that only has it inside, and is ready for the next.
    /// </summary>
    public void TurnTheFirst()
    {
        if (Asked.Length == 0)
            return;

        var found = _all.Where(IsFound).ToList();
        if ((found.Find(tag => Name(tag).StartsWith(Asked, StringComparison.Ordinal)) ?? found.FirstOrDefault())
            is not { } first)
            return;

        first.Turn();
        Words = "";
    }

    private string Asked => SearchedText.Fold(Words.Trim().TrimStart('#'));

    private bool IsFound(IOfferedTag tag) => Name(tag).Contains(Asked, StringComparison.Ordinal);

    private static string Name(IOfferedTag tag) => SearchedText.Fold(tag.Tag.Name);

    private void Find()
    {
        Shown = Asked.Length == 0 ? _all : [.. _all.Where(tag => tag.IsInUse || IsFound(tag))];
        OnPropertyChanged(nameof(FoundNothing));
    }
}
