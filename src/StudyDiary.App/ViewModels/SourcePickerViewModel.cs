// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Choosing an entry's source: one of the diary's papers, or none, and a page.
/// </summary>
public sealed class SourcePickerViewModel : ViewModelBase
{
    private static readonly PaperChoice None = new(Paper: null, "No source");

    // What the entry had, for what is not on screen to change.
    private readonly Source? _original;

    // A paper that is deleted by now can be kept, but not chosen anew.
    private readonly PaperChoice? _deleted;

    private IReadOnlyList<PaperChoice> _choices = [];
    private PaperChoice _selected = None;
    private int? _page;

    internal SourcePickerViewModel(IReadOnlyList<Paper> papers, Source? source)
    {
        _original = source;
        _deleted = source?.PaperName is { } name ? new PaperChoice(Paper: null, name) : null;
        _page = source?.Page;
        Offer(papers);
        Selected = _deleted ?? ChoiceOf(source?.PaperId) ?? None;
    }

    /// <summary>One for a text that can have no source.</summary>
    internal static SourcePickerViewModel Empty() => new([], source: null);

    public IReadOnlyList<PaperChoice> Choices
    {
        get => _choices;
        private set
        {
            if (SetField(ref _choices, value))
                OnPropertyChanged(nameof(HasChoices));
        }
    }

    /// <summary>
    /// False in a diary without papers, where nothing asks for a source.
    /// </summary>
    public bool HasChoices => Choices.Count > 1;

    public PaperChoice? Selected
    {
        get => _selected;
        set
        {
            // A list on screen drops its selection while its choices change.
            if (value is not null && SetField(ref _selected, value))
                OnPropertyChanged(nameof(HasSource));
        }
    }

    public bool HasSource => _selected != None;

    /// <summary>The page, or null for the whole paper.</summary>
    public int? Page
    {
        get => _page;
        set => SetField(ref _page, value is < 1 ? null : value);
    }

    /// <summary>The papers there are now. What is chosen stays chosen.</summary>
    internal void Offer(IReadOnlyList<Paper> papers)
    {
        var chosen = _selected.Paper?.Id;

        Choices = [None, .. _deleted is null ? [] : (PaperChoice[])[_deleted], .. papers.Select(PaperChoice.For)];
        if (chosen is not null)
            Selected = ChoiceOf(chosen) ?? None;
        OnPropertyChanged(nameof(Selected));
    }

    internal void Clear()
    {
        Selected = None;
        Page = null;
    }

    /// <summary>What is chosen, or null for no source.</summary>
    internal Source? Read() => _selected switch
    {
        { Paper: { } paper } => Source.From(
            paper.Id, Page, isAnswer: _original is { IsAnswer: true } && _original.PaperId == paper.Id),
        _ when _selected == _deleted => Source.FromDeleted(_deleted.Name, Page, _original!.IsAnswer),
        _ => null,
    };

    private PaperChoice? ChoiceOf(Guid? id) =>
        id is null ? null : Choices.FirstOrDefault(choice => choice.Paper?.Id == id);
}
