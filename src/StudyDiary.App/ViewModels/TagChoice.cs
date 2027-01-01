// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>What a filter asks of one tag.</summary>
public enum TagUse
{
    Ignored,
    Wanted,
    Unwanted,
}

/// <summary>
/// One of the diary's tags as the filter offers it, in the navigation and
/// among the filter's own choices.
/// </summary>
public sealed class TagChoice : ViewModelBase, IOfferedTag
{
    private readonly FilterViewModel _filter;
    private TagUse _use;

    internal TagChoice(Tag tag, TagUse use, FilterViewModel filter)
    {
        Tag = tag;
        _use = use;
        _filter = filter;
    }

    public Tag Tag { get; }

    public string Name => $"#{Tag.Name}";

    /// <summary>The name, saying so when the tag is one to leave out.</summary>
    public string Label => Use == TagUse.Unwanted ? $"not {Name}" : Name;

    public TagUse Use
    {
        get => _use;
        internal set
        {
            if (!SetField(ref _use, value))
                return;

            OnPropertyChanged(nameof(Label));
            OnPropertyChanged(nameof(IsWanted));
            OnPropertyChanged(nameof(IsUnwanted));
        }
    }

    public bool IsInUse => Use != TagUse.Ignored;

    public bool IsWanted => Use == TagUse.Wanted;

    public bool IsUnwanted => Use == TagUse.Unwanted;

    /// <summary>From ignored to wanted, to unwanted, and round again.</summary>
    public void Turn() => _filter.Turn(this);

    /// <summary>Asks for this tag alone, or no longer, if it already was.</summary>
    public void ToggleAlone() => _filter.ToggleAlone(this);
}
