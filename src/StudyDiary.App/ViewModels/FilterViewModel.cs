// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Which entries the diary's list shows, by tags, days, words and paper (DESIGN §4).
/// Every kind of question asked must hold. A new kind is a property here, a
/// line in <see cref="Matches"/> and one in <c>Parts</c>.
/// </summary>
public sealed class FilterViewModel : ViewModelBase
{
    private static readonly PaperChoice AnyPaper = new(Paper: null, "Any paper");

    private readonly TimeProvider _clock;
    private readonly Action _changed;

    private string _words = "";
    private IReadOnlyList<TagChoice> _tags = [];
    private IReadOnlyList<PaperChoice> _papers = [AnyPaper];
    private PaperChoice _paper = AnyPaper;
    private bool _anyTagWillDo;
    private bool _isUntagged;
    private bool _isWithoutQuestion;
    private bool _isUnfolded;
    private bool _isChangingSeveral;

    /// <param name="changed">Told after each change to what is asked.</param>
    public FilterViewModel(TimeProvider clock, Action changed)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(changed);

        _clock = clock;
        _changed = changed;
        Written = new DayFilterViewModel("written", canBeNever: false, Announce);
        Edited = new DayFilterViewModel("edited", canBeNever: true, Announce);
    }

    /// <summary>
    /// The words to look for, as typed. Each must be somewhere in the title or
    /// body, or in a tag, without regard to capitals. One with a # in front
    /// may instead begin a tag.
    /// </summary>
    public string Words
    {
        get => _words;
        set
        {
            if (SetField(ref _words, value ?? ""))
                Announce();
        }
    }

    public DayFilterViewModel Written { get; }

    public DayFilterViewModel Edited { get; }

    // Tags

    /// <summary>Every tag in the diary, by name.</summary>
    public IReadOnlyList<TagChoice> Tags
    {
        get => _tags;
        private set
        {
            if (!SetField(ref _tags, value))
                return;

            OnPropertyChanged(nameof(HasTags));
            TagFinder.Offer(value);
        }
    }

    /// <summary>Finds one of them by typing.</summary>
    public TagFinder TagFinder { get; } = new();

    public bool HasTags => Tags.Count > 0;

    /// <summary>True when one of the wanted tags is enough, not all.</summary>
    public bool AnyTagWillDo
    {
        get => _anyTagWillDo;
        set
        {
            if (SetField(ref _anyTagWillDo, value))
                Announce();
        }
    }

    /// <summary>All or any is a question only from two wanted tags on.</summary>
    public bool WantsSeveralTags => Wanted().Count() > 1;

    /// <summary>
    /// True for entries with no tag at all. It rules out every wanted tag,
    /// so choosing either lets go of the other.
    /// </summary>
    public bool IsUntagged
    {
        get => _isUntagged;
        set
        {
            if (value == _isUntagged)
                return;

            ChangeSeveral(() =>
            {
                SetField(ref _isUntagged, value);
                if (value)
                    LetGoOfWantedTags();
            });
        }
    }

    internal void Turn(TagChoice tag) => ChangeSeveral(() =>
    {
        tag.Use = tag.Use switch
        {
            TagUse.Ignored => TagUse.Wanted,
            TagUse.Wanted => TagUse.Unwanted,
            _ => TagUse.Ignored,
        };
        if (tag.IsWanted)
            IsUntagged = false;
    });

    internal void ToggleAlone(TagChoice tag) => ChangeSeveral(() =>
    {
        var isAlone = tag.IsWanted && Tags.Count(other => other.Use != TagUse.Ignored) == 1;
        IgnoreEveryTag();
        tag.Use = isAlone ? TagUse.Ignored : TagUse.Wanted;
    });

    /// <summary>Asks for this tag and no other.</summary>
    internal void ShowAlone(Tag tag) => ChangeSeveral(() =>
    {
        IgnoreEveryTag();
        Tags.Single(choice => choice.Tag == tag).Use = TagUse.Wanted;
    });

    /// <summary>
    /// Offers the tags the entries have now. One that is asked about stays
    /// when its last entry loses it: a filter must not change by itself.
    /// </summary>
    public void OfferTagsOf(IEnumerable<Entry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var uses = Tags.ToDictionary(choice => choice.Tag, choice => choice.Use);
        var tags = entries.SelectMany(entry => entry.Tags)
            .Concat(uses.Where(use => use.Value != TagUse.Ignored).Select(use => use.Key))
            .Distinct()
            .OrderBy(tag => tag.Name, StringComparer.InvariantCultureIgnoreCase)
            .ToList();

        // By name, since a tag whose capitals changed still counts as the
        // same one. Left alone when nothing changed, to keep the focus.
        if (!tags.Select(tag => tag.Name).SequenceEqual(Tags.Select(choice => choice.Tag.Name)))
            Tags = [.. tags.Select(
                tag => new TagChoice(tag, uses.GetValueOrDefault(tag), filter: this))];
    }

    private IEnumerable<TagChoice> Wanted() => Tags.Where(choice => choice.IsWanted);

    private void LetGoOfWantedTags()
    {
        foreach (var choice in Wanted())
            choice.Use = TagUse.Ignored;
    }

    private void IgnoreEveryTag()
    {
        foreach (var choice in Tags)
            choice.Use = TagUse.Ignored;
        IsUntagged = false;
    }

    // Questions

    /// <summary>
    /// True for entries that are never asked, since they have no question
    /// (DESIGN §4).
    /// </summary>
    public bool IsWithoutQuestion
    {
        get => _isWithoutQuestion;
        set
        {
            if (SetField(ref _isWithoutQuestion, value))
                Announce();
        }
    }

    // Papers

    /// <summary>Every paper in the diary, after the choice of any.</summary>
    public IReadOnlyList<PaperChoice> Papers
    {
        get => _papers;
        private set
        {
            if (SetField(ref _papers, value))
                OnPropertyChanged(nameof(HasPapers));
        }
    }

    public bool HasPapers => Papers.Count > 1;

    /// <summary>The paper the entries came from.</summary>
    public PaperChoice? Paper
    {
        get => _paper;
        set
        {
            // A list on screen drops its selection while its papers change.
            if (value is not null && SetField(ref _paper, value))
                Announce();
        }
    }

    /// <summary>
    /// Offers the papers there are now. One that is asked about stays, unless
    /// it was deleted: no entry can come from it any more.
    /// </summary>
    internal void OfferPapers(IEnumerable<Paper> papers)
    {
        var asked = _paper.Paper?.Id;
        Papers = [AnyPaper, .. papers.Select(PaperChoice.For)];
        Paper = Papers.FirstOrDefault(choice => choice.Paper?.Id == asked) ?? AnyPaper;
        OnPropertyChanged(nameof(Paper));
    }

    /// <summary>Asks for what came from this paper and nothing else.</summary>
    internal void ShowPaperAlone(Paper paper) => ChangeSeveral(() =>
    {
        Clear();
        Paper = Papers.Single(choice => choice.Paper == paper);
    });

    // The filter as a whole

    /// <summary>True while the choices beyond the words are on screen.</summary>
    public bool IsUnfolded
    {
        get => _isUnfolded;
        set => SetField(ref _isUnfolded, value);
    }

    public bool IsOn => Parts().Any();

    /// <summary>
    /// What is asked, such as "Filter: #physics, written this week", or null
    /// while nothing is.
    /// </summary>
    public string? Description => IsOn ? $"Filter: {string.Join(", ", Parts())}" : null;

    public void Clear() => ChangeSeveral(() =>
    {
        Words = "";
        TagFinder.Words = "";
        IgnoreEveryTag();
        AnyTagWillDo = false;
        IsWithoutQuestion = false;
        Paper = AnyPaper;
        Written.Clear();
        Edited.Clear();
    });

    public bool Matches(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
        var editedOn = entry.ModifiedAt is { } at ? DateOnly.FromDateTime(at.DateTime) : (DateOnly?)null;

        return MatchesTags(entry.Tags)
            && !(IsWithoutQuestion && entry.HasQuestion)
            && (_paper.Paper is not { } paper || entry.Source?.PaperId == paper.Id)
            && Written.Matches(entry.CreatedOn, today)
            && Edited.Matches(editedOn, today)
            && WordsTyped().All(word => IsIn(entry, word));
    }

    private bool MatchesTags(ImmutableArray<Tag> tags)
    {
        if (IsUntagged && tags.Length > 0)
            return false;

        if (Tags.Any(choice => choice.IsUnwanted && tags.Contains(choice.Tag)))
            return false;

        var wanted = Wanted().Select(choice => choice.Tag).ToList();
        return wanted.Count == 0
            || (AnyTagWillDo ? wanted.Any(tags.Contains) : wanted.All(tags.Contains));
    }

    private static bool IsIn(Entry entry, string word) =>
        IsInText(entry.Title, word)
        || IsInText(entry.Body, word)
        || entry.Tags.Any(tag => word.StartsWith('#')
            ? tag.Name.StartsWith(word[1..], StringComparison.OrdinalIgnoreCase)
            : tag.Name.Contains(word, StringComparison.OrdinalIgnoreCase));

    // An image's file name is random and never shown, so only its label counts.
    private static bool IsInText(string text, string word) =>
        AttachmentName.WithoutReferences(text).Contains(word, StringComparison.OrdinalIgnoreCase);

    private string[] WordsTyped() =>
        Words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); // null: any white space

    // One part for each kind of question asked, in words.
    private IEnumerable<string> Parts()
    {
        var wanted = Wanted().Select(choice => choice.Name).ToList();
        if (wanted.Count > 0)
            yield return string.Join(AnyTagWillDo ? " or " : " and ", wanted);

        if (IsUntagged)
            yield return "no tags";

        foreach (var choice in Tags.Where(choice => choice.IsUnwanted))
            yield return choice.Label;

        if (IsWithoutQuestion)
            yield return "without a question";

        if (_paper != AnyPaper)
            yield return $"from {_paper.Name}";

        if (Written.IsOn)
            yield return Written.Describe();

        if (Edited.IsOn)
            yield return Edited.Describe();

        if (WordsTyped() is { Length: > 0 } words)
            yield return $"“{string.Join(' ', words)}”";
    }

    // Several changes that are one to the user are announced once.
    private void ChangeSeveral(Action change)
    {
        if (_isChangingSeveral)
        {
            change();
            return;
        }

        _isChangingSeveral = true;
        try
        {
            change();
        }
        finally
        {
            _isChangingSeveral = false;
        }

        Announce();
    }

    private void Announce()
    {
        if (_isChangingSeveral)
            return;

        OnPropertyChanged(nameof(WantsSeveralTags));
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Description));
        _changed();
    }
}
