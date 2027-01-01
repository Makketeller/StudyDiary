// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>Which of the entries practice serves, and in what order.</summary>
public enum PracticeOrder
{
    Shuffled,
    OldestFirst,
    NewestFirst,
    Handful,
}

/// <summary>An order and the words it is chosen by.</summary>
public sealed record PracticeChoice(PracticeOrder Order, string Name);

/// <summary>What was chosen: which entries, in what order, and in words what they are.</summary>
/// <param name="Filter">What they were narrowed by, or null for all there are.</param>
internal sealed record PracticePlan(IReadOnlyCollection<Entry> Entries, PracticeOrder Order, string? Filter);

/// <summary>
/// The questions before free practice starts: which entries, by their tags, and
/// how to go through them (DESIGN §4). It begins with what the diary's list
/// shows. What is chosen here holds for this practice only, and the list stays
/// as it is. Made by the diary, which learns the answer through <c>start</c>.
/// </summary>
public sealed class PracticeStartViewModel : ViewModelBase
{
    private readonly IReadOnlyList<Entry> _all;
    private readonly Action<PracticePlan> _start;
    private readonly Action _cancel;

    private IReadOnlyList<Entry> _entries;
    private string? _filter;
    private IReadOnlyList<PracticeTag> _tags = [];
    private PracticeChoice _selected;

    /// <param name="all">Every entry of the diary.</param>
    /// <param name="shown">Those the list shows.</param>
    /// <param name="filter">What the list is narrowed to, or null.</param>
    internal PracticeStartViewModel(
        IEnumerable<Entry> all, IEnumerable<Entry> shown, string? filter,
        Action<PracticePlan> start, Action cancel)
    {
        _all = Askable(all);
        _start = start;
        _cancel = cancel;
        _selected = Choices[0];
        _filter = filter;
        _entries = Askable(shown);
        OfferTags();
    }

    /// <summary>What will be practised, in words.</summary>
    public string What => (CanStart, _filter, ChosenTags) switch
    {
        (false, null, _) => "There is nothing to practise until you have written an entry with a question.",
        (false, _, _) => $"{_filter}. No entry with a question matches it.",
        (true, null, null) => HasTags
            ? "Every entry with a question, or press tags."
            : "Every entry with a question.",
        _ => Narrowed!,
    };

    public bool CanStart => _entries.Count > 0;

    // Tags

    /// <summary>
    /// The tags there are to choose from: those that some of the entries have,
    /// so that each of them leads to fewer, and none to nothing.
    /// </summary>
    public IReadOnlyList<PracticeTag> Tags
    {
        get => _tags;
        private set
        {
            if (!SetField(ref _tags, value))
                return;

            OnPropertyChanged(nameof(HasTags));
            TagFinder.Words = "";
            TagFinder.Offer(value);
        }
    }

    public bool HasTags => Tags.Count > 0;

    /// <summary>Finds one of them by typing.</summary>
    public TagFinder TagFinder { get; } = new();

    /// <summary>True while the list's filter narrows this too.</summary>
    public bool IsFiltered => _filter is not null;

    /// <summary>Chooses from the whole diary. The list keeps its filter.</summary>
    public void UseWholeDiary()
    {
        _filter = null;
        _entries = _all;
        OfferTags();
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(What));
    }

    private void OfferTags() => Tags =
    [
        .. _entries.SelectMany(entry => entry.Tags)
            .GroupBy(tag => tag)
            .Where(tag => tag.Count() < _entries.Count)
            .Select(tag => tag.Key)
            .OrderBy(tag => tag.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(tag => new PracticeTag(tag, turned: () => OnPropertyChanged(nameof(What)))),
    ];

    // One of them is enough: who presses two subjects wants both, and hardly
    // the few entries that are about both at once.
    private string? ChosenTags =>
        Tags.Where(tag => tag.IsChosen).Select(tag => tag.Name).ToList() is { Count: > 0 } names
            ? string.Join(" or ", names)
            : null;

    private string? Narrowed => (_filter, ChosenTags) switch
    {
        (_, null) => _filter,
        (null, var tags) => $"Tags: {tags}",
        var (filter, tags) => $"{filter}, {tags}",
    };

    private IReadOnlyList<Entry> Chosen()
    {
        var tags = Tags.Where(choice => choice.IsChosen).Select(choice => choice.Tag).ToList();
        return tags.Count == 0 ? _entries : [.. _entries.Where(entry => tags.Exists(tag => entry.Tags.Contains(tag)))];
    }

    private static IReadOnlyList<Entry> Askable(IEnumerable<Entry> entries) =>
        [.. entries.Where(entry => entry.HasQuestion)];

    // The order

    public IReadOnlyList<PracticeChoice> Choices { get; } =
    [
        new(PracticeOrder.Shuffled, "All of them, shuffled"),
        new(PracticeOrder.OldestFirst, "All of them, oldest first"),
        new(PracticeOrder.NewestFirst, "All of them, newest first"),
        new(PracticeOrder.Handful, "A random handful"),
    ];

    public PracticeChoice Selected
    {
        get => _selected;
        set
        {
            // A list says null while it is being taken down.
            if (value is not null)
                SetField(ref _selected, value);
        }
    }

    public void Start() => _start(new PracticePlan(Chosen(), Selected.Order, Narrowed));

    public void Cancel() => _cancel();
}
