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
/// How a diary that opens differs from the app's last save of it, counted
/// in entries: it was changed outside the app, by hand or by a mistake, and
/// the app cannot tell which (DESIGN §7).
/// </summary>
public sealed record OutsideChange(int Gone, int Added, int Changed)
{
    // Null when the entries are the same, as after a change of spacing only.
    internal static OutsideChange? Between(PayloadDto lastSaved, PayloadDto now)
    {
        var before = lastSaved.Entries.ToDictionary(entry => entry.Id, AsText);
        var after = now.Entries.ToDictionary(entry => entry.Id, AsText);

        var change = new OutsideChange(
            Gone: before.Keys.Count(id => !after.ContainsKey(id)),
            Added: after.Keys.Count(id => !before.ContainsKey(id)),
            Changed: before.Count(pair =>
                after.TryGetValue(pair.Key, out var text) && text != pair.Value));

        return change == new OutsideChange(0, 0, 0) ? null : change;
    }

    // As the file would hold it, so every field counts and one added later
    // counts by itself.
    private static string AsText(EntryDto entry) =>
        JsonSerializer.Serialize(entry, StudyDiaryJson.Context.EntryDto);
}
