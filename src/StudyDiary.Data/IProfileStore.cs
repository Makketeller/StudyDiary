// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// An open profile: what is written in it, and what keeps the whole of it
/// safe. The diary takes only the <see cref="IDiaryStore"/> part, and its
/// reviews only the <see cref="IEntryStore"/> part of that (ARCHITECTURE).
/// </summary>
/// <remarks>
/// A backup or export that fails for a reason outside the app, such as a
/// folder that is not there, throws <see cref="IOException"/> or
/// <see cref="UnauthorizedAccessException"/>. The diary is unchanged, so
/// the caller says so and carries on (DESIGN §7).
/// </remarks>
public interface IProfileStore : IDiaryStore
{
    /// <summary>The name the user knows this diary by.</summary>
    string ProfileName { get; }

    /// <summary>
    /// The entries a copy holds and this diary no longer does.
    /// </summary>
    /// <exception cref="System.Text.Json.JsonException">
    /// The copy does not pass the check.
    /// </exception>
    Task<IReadOnlyList<LostEntry>> FindLostEntriesAsync(DiaryCopy copy);

    /// <summary>
    /// Holds a lost entry again, with its box and its review history as the
    /// copy held them, and any of its images that this diary lacks, and the
    /// paper it came from likewise.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// An entry with this id is already held. Nothing is changed.
    /// </exception>
    Task BringBackAsync(LostEntry lost);

    /// <summary>
    /// Makes an entry of every thought that quick capture has left for this
    /// diary (DESIGN §9), all in one save.
    /// </summary>
    Task<TakenIn> TakeInCapturedAsync();

    /// <summary>
    /// Writes a backup to <paramref name="file"/>, replacing one already
    /// there only once the new one is whole.
    /// </summary>
    Task BackUpAsync(string file);

    /// <summary>
    /// Keeps a backup in the folder the user chose, if the diary holds
    /// anything and has changed since the newest one there (DESIGN §7).
    /// </summary>
    Task BackUpAutomaticallyAsync(string chosenFolder);

    /// <summary>
    /// This diary's newest automatic backup in the folder, or null.
    /// </summary>
    DiaryCopy? NewestAutomaticBackup(string chosenFolder);

    /// <summary>
    /// Whether a copy is an automatic backup of this diary, not of another
    /// one that keeps its backups in the same folder.
    /// </summary>
    bool IsOwnAutomaticBackup(DiaryCopy copy, string chosenFolder);

    /// <summary>
    /// Writes each entry as a markdown file, with its images beside it, into a
    /// new folder inside <paramref name="chosenFolder"/>. Returns the new
    /// folder.
    /// </summary>
    /// <param name="only">The ids to write, or null for every entry.</param>
    Task<string> ExportAsync(string chosenFolder, IReadOnlySet<Guid>? only = null);

    /// <summary>
    /// Writes the daily log as a markdown file for each day, with its images
    /// beside it, into a new folder inside <paramref name="chosenFolder"/>.
    /// Returns the new folder.
    /// </summary>
    Task<string> ExportLogAsync(string chosenFolder);

    /// <summary>
    /// Waits for whatever is being written, then refuses every later change:
    /// a restore is about to replace what this store holds.
    /// </summary>
    Task CloseAsync();
}
