// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.Domain.Entries;

/// <summary>
/// One thing you want to remember: a title, a body, and where it sits on the
/// ladder. An entity, not a value - two entries with identical text are
/// different entries, and editing one leaves it the same entry (ARCHITECTURE).
/// </summary>
public sealed class Entry
{
    public Guid Id { get; }
    public string Title { get; private set; }
    public string Body { get; private set; }
    public DateOnly CreatedOn { get; }
    public DateTimeOffset CreatedAt { get; }
    public ReviewState ReviewState { get; private set; }

    /// <summary>
    /// When the title or body last changed, or null if they never have.
    /// Never read by scheduling (DESIGN §2).
    /// </summary>
    public DateTimeOffset? ModifiedAt { get; private set; }

    /// <summary>
    /// Its labels, each once, in the order given. Empty is the normal case,
    /// not a gap to fill (DESIGN §10). Never read by scheduling (DESIGN §2).
    /// </summary>
    public ImmutableArray<Tag> Tags { get; private set; }

    /// <summary>
    /// The paper it came from, or null, which is the normal case. Never read by
    /// scheduling (DESIGN §2).
    /// </summary>
    public Source? Source { get; private set; }

    /// <summary>
    /// Rebuilds an entry that already exists, e.g. when loading from storage.
    /// To write a new one, use <see cref="Create"/>.
    /// </summary>
    public Entry(
        Guid id,
        string title,
        string body,
        DateOnly createdOn,
        DateTimeOffset createdAt,
        ReviewState reviewState,
        DateTimeOffset? modifiedAt,
        IEnumerable<Tag> tags,
        Source? source)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("An entry needs an id.", nameof(id));

        ArgumentNullException.ThrowIfNull(reviewState);
        RequireText(title, body);

        Id = id;
        Title = title;
        Body = body;
        CreatedOn = createdOn;
        CreatedAt = createdAt;
        ReviewState = reviewState;
        ModifiedAt = modifiedAt;
        Tags = WithoutRepeats(tags);
        Source = source;
    }

    /// <summary>
    /// A newly written entry: fresh id, box 1, entered on its creation day
    /// (DESIGN §3), no tags and
    /// no source. Both dates arrive from the App layer's TimeProvider.
    /// </summary>
    public static Entry Create(
        string title,
        string body,
        DateOnly createdOn,
        DateTimeOffset createdAt) =>
        new(Guid.NewGuid(),
            title,
            body,
            createdOn,
            createdAt,
            new ReviewState(1, createdOn),
            modifiedAt: null,
            tags: [],
            source: null);

    /// <summary>
    /// Whether there is something to ask. An entry without a question is kept
    /// and never served, until it is given one (DESIGN §4).
    /// </summary>
    public bool HasQuestion => !string.IsNullOrWhiteSpace(Title);

    /// <summary>
    /// True when neither title nor body holds anything but whitespace: the
    /// one entry no review shape can use (DESIGN §2).
    /// </summary>
    public static bool IsBlank(string title, string body) =>
        string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(body);

    /// <summary>
    /// Changes the entry's words and nothing else: its dates, box and place
    /// in the list all stay (DESIGN §2).
    /// </summary>
    public void Edit(string title, string body, DateTimeOffset modifiedAt)
    {
        RequireText(title, body);

        Title = title;
        Body = body;
        ModifiedAt = modifiedAt;
    }

    /// <summary>
    /// Replaces every tag and changes nothing else. Tagging is not editing,
    /// so <see cref="ModifiedAt"/> stays (DESIGN §10).
    /// </summary>
    public void SetTags(IEnumerable<Tag> tags) => Tags = WithoutRepeats(tags);

    /// <summary>
    /// Replaces the source and changes nothing else. Like tagging, it is not
    /// editing (DESIGN §9).
    /// </summary>
    public void SetSource(Source? source) => Source = source;

    /// <summary>Replaces scheduling state with the scheduler's result.</summary>
    public void ApplyReview(ReviewState newState)
    {
        ArgumentNullException.ThrowIfNull(newState);
        ReviewState = newState;
    }

    // One rule with two ways in, the constructor and SetTags.
    private static ImmutableArray<Tag> WithoutRepeats(IEnumerable<Tag> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        var distinct = tags.Distinct().ToImmutableArray();
        if (distinct.Contains(null!))
            throw new ArgumentException("A tag is null.", nameof(tags));

        return distinct;
    }

    // One rule with two ways in, the constructor and Edit.
    private static void RequireText(string title, string body)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(body);

        if (IsBlank(title, body))
            throw new ArgumentException("An entry needs a title or a body.");
    }
}
