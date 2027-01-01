// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>One of the tags free practice can be narrowed to, before it starts.</summary>
public sealed class PracticeTag : ViewModelBase, IOfferedTag
{
    private readonly Action _turned;
    private bool _isChosen;

    internal PracticeTag(Tag tag, Action turned)
    {
        Tag = tag;
        _turned = turned;
    }

    public Tag Tag { get; }

    public string Name => $"#{Tag.Name}";

    public bool IsChosen
    {
        get => _isChosen;
        private set => SetField(ref _isChosen, value);
    }

    public bool IsInUse => IsChosen;

    public void Turn()
    {
        IsChosen = !IsChosen;
        _turned();
    }
}
