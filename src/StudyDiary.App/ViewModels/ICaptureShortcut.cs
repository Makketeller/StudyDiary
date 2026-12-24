// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The shortcut that opens quick capture, kept by the system and not by the app
/// (DESIGN §9). An interface, since each system keeps it in a way of its own.
/// Whatever goes wrong is an <see cref="IOException"/> or an
/// <see cref="UnauthorizedAccessException"/>.
/// </summary>
public interface ICaptureShortcut
{
    /// <summary>
    /// The command to give the system's keyboard settings by hand, or null
    /// where the app can set the shortcut itself.
    /// </summary>
    string? CommandToSetByHand { get; }

    /// <summary>The keys that open quick capture for this diary, or null.</summary>
    Task<ShortcutKeys?> FindAsync();

    /// <summary>Whether something else on the computer has these keys.</summary>
    Task<bool> IsTakenAsync(ShortcutKeys keys);

    /// <summary>
    /// Whether it opens quick capture for a diary that this one should not take
    /// it from unasked: this is a copy opened to try something out.
    /// </summary>
    Task<bool> IsAnotherDiarysAsync();

    /// <summary>Sets the shortcut, in place of the one there was.</summary>
    Task SetAsync(ShortcutKeys keys);

    Task RemoveAsync();

    /// <summary>
    /// Points the shortcut, if there is one, at the program that is running:
    /// a new version is often a new file in another place.
    /// </summary>
    Task FollowProgramAsync();
}
