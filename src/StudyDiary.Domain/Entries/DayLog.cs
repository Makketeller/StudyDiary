// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Entries;

/// <summary>
/// One post in the daily log: free writing that belongs to a calendar day
/// (DESIGN §8). Not an <see cref="Entry"/>: it has no box, and nothing ever
/// asks for it in review.
/// </summary>
public sealed class DayLog
{
    public Guid Id { get; }
    public string Body { get; private set; }

    /// <summary>The day the post belongs to, which is what gets surfaced.</summary>
    public DateOnly CreatedOn { get; }

    /// <summary>
    /// When it was saved. Orders the posts of one day, and never decides
    /// which day that is: a post begun before midnight may be saved after.
    /// </summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>When the words last changed, or null if they never have.</summary>
    public DateTimeOffset? ModifiedAt { get; private set; }

    /// <summary>
    /// Rebuilds a post that already exists, e.g. when loading from storage.
    /// To write a new one, use <see cref="Create"/>.
    /// </summary>
    public DayLog(
        Guid id,
        string body,
        DateOnly createdOn,
        DateTimeOffset createdAt,
        DateTimeOffset? modifiedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A log post needs an id.", nameof(id));

        RequireText(body);

        Id = id;
        Body = body;
        CreatedOn = createdOn;
        CreatedAt = createdAt;
        ModifiedAt = modifiedAt;
    }

    /// <summary>
    /// A newly written post with a fresh id. Both dates arrive from the App
    /// layer's TimeProvider.
    /// </summary>
    public static DayLog Create(string body, DateOnly createdOn, DateTimeOffset createdAt) =>
        new(Guid.NewGuid(), body, createdOn, createdAt, modifiedAt: null);

    /// <summary>Changes the words and nothing else: the post keeps its day.</summary>
    public void Edit(string body, DateTimeOffset modifiedAt)
    {
        RequireText(body);

        Body = body;
        ModifiedAt = modifiedAt;
    }

    // One rule with two ways in, the constructor and Edit.
    private static void RequireText(string body)
    {
        ArgumentNullException.ThrowIfNull(body);

        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("A log post needs some text.", nameof(body));
    }
}
