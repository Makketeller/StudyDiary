// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The images in entries, each a file of its own beside the diary (DESIGN §7).
/// Nothing here deletes one: an entry that is gone may still be brought back.
/// </summary>
/// <remarks>
/// A disk that is full, or a file that cannot be read, is an
/// <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>. No
/// entry has changed, so the caller says so and carries on.
/// </remarks>
public interface IAttachments
{
    /// <summary>
    /// Keeps a copy of an image under a new name, also when the same one is
    /// already kept: a file belongs to one entry only (DESIGN §7).
    /// </summary>
    /// <returns>The name, or null when it is no kind of image the app shows.</returns>
    Task<string?> AddAsync(Stream image);

    /// <summary>Opens an attachment to read, or null when its file is missing.</summary>
    /// <exception cref="ArgumentException">
    /// Not a name an attachment can have (<see cref="AttachmentName"/>).
    /// </exception>
    Stream? Open(string name);
}
