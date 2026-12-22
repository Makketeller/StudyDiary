// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// One of the app's own recovery copies: a folder under <c>recovery/</c>
/// holding both files, named for when it was taken (DESIGN §7). App can
/// read when it was taken and hand it back, but only Data can make one, so
/// nothing can point Restore at a folder of its own (ARCHITECTURE).
/// </summary>
public sealed record RecoveryCopy : DiaryCopy
{
    private RecoveryCopy(string folder, TimestampedName name) : base(name.Time)
    {
        Folder = folder;
        Name = name;
    }

    internal string Folder { get; }

    // Orders the copies, those taken in the same second included.
    internal TimestampedName Name { get; }

    // Null unless the folder's name is one of ours (ARCHITECTURE).
    internal static RecoveryCopy? FromFolder(string folder) =>
        TimestampedName.Read(Path.GetFileName(folder)) is { } name
            ? new RecoveryCopy(folder, name)
            : null;

    internal override Task<ProfileFiles> ReadFilesAsync() => ProfileFiles.ReadAsync(Folder);
}
