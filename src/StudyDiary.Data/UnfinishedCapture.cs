// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The words a quick capture window was closed on without saving: those of an
/// entry, and those of a post in the daily log.
/// </summary>
public sealed record UnfinishedCapture(string Title, string Tags, string Body, string LogBody)
{
    public static UnfinishedCapture None { get; } = new("", "", "", "");

    /// <summary>These words with later ones after them, field by field.</summary>
    internal UnfinishedCapture Then(UnfinishedCapture later) => new(
        Joined(Title, "\n", later.Title),
        Joined(Tags, " ", later.Tags),
        Joined(Body, "\n\n", later.Body),
        Joined(LogBody, "\n\n", later.LogBody));

    private static string Joined(string first, string between, string second) =>
        first.Length == 0 ? second
        : second.Length == 0 ? first
        : first + between + second;
}
