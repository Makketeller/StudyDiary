// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json;

namespace StudyDiary.Data;

/// <summary>
/// How a diary that opens differs from the app's last save of it: it was
/// changed outside the app, by hand or by a mistake, and the app cannot tell
/// which (DESIGN §7).
/// </summary>
public sealed record OutsideChange(
    OutsideChange.Counts Entries, OutsideChange.Counts DayLogs, OutsideChange.Counts Papers)
{
    /// <summary>How many are gone, new, and held with other content.</summary>
    public sealed record Counts(int Gone, int Added, int Changed)
    {
        internal static Counts None { get; } = new(0, 0, 0);
    }

    // Null when both are the same, as after a change of spacing only.
    internal static OutsideChange? Between(PayloadDto lastSaved, PayloadDto now)
    {
        var change = new OutsideChange(
            Count(TextsById(lastSaved.Entries), TextsById(now.Entries)),
            Count(TextsById(lastSaved.DayLogs), TextsById(now.DayLogs)),
            Count(TextsById(lastSaved.Papers), TextsById(now.Papers)));

        return change == new OutsideChange(Counts.None, Counts.None, Counts.None) ? null : change;
    }

    private static Counts Count(Dictionary<Guid, string> before, Dictionary<Guid, string> after) =>
        new(
            Gone: before.Keys.Count(id => !after.ContainsKey(id)),
            Added: after.Keys.Count(id => !before.ContainsKey(id)),
            Changed: before.Count(pair =>
                after.TryGetValue(pair.Key, out var text) && text != pair.Value));

    // As the file would hold it, so every field counts and one added later
    // counts by itself.
    private static Dictionary<Guid, string> TextsById(IEnumerable<EntryDto> entries) =>
        entries.ToDictionary(
            entry => entry.Id,
            entry => JsonSerializer.Serialize(entry, StudyDiaryJson.Context.EntryDto));

    private static Dictionary<Guid, string> TextsById(IEnumerable<DayLogDto> posts) =>
        posts.ToDictionary(
            post => post.Id,
            post => JsonSerializer.Serialize(post, StudyDiaryJson.Context.DayLogDto));

    private static Dictionary<Guid, string> TextsById(IEnumerable<PaperDto> papers) =>
        papers.ToDictionary(
            paper => paper.Id,
            paper => JsonSerializer.Serialize(paper, StudyDiaryJson.Context.PaperDto));
}
