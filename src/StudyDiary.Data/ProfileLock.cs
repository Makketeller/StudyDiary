// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// Holds a profile for this copy of the app until disposed or until the app
/// ends, a crash included (DESIGN §7). The operating system holds the lock,
/// not the file's existence, so the file is left where it is afterwards.
/// </summary>
public sealed class ProfileLock : IDisposable
{
    private static readonly TimeSpan BetweenTries = TimeSpan.FromMilliseconds(100);

    private readonly FileStream _file;

    private ProfileLock(FileStream file)
    {
        _file = file;
    }

    /// <summary>
    /// Takes the profile, creating its folder if needed, or returns null when
    /// another copy of the app has it.
    /// </summary>
    public static ProfileLock? TryTake(string profileFolder)
    {
        Directory.CreateDirectory(profileFolder);
        var path = Path.Combine(profileFolder, DataLayout.LockFileName);

        try
        {
            // FileShare.None is the lock: it asks the system to let nobody
            // else open the file while this stream is open.
            return new ProfileLock(new FileStream(
                path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
        }
        // The file is there and will not open. A full disk, the other likely
        // IOException, could not have created it.
        catch (IOException) when (File.Exists(path))
        {
            return null;
        }
    }

    /// <summary>
    /// Like <see cref="TryTake"/>, but waits for a copy of the app that is
    /// about to close.
    /// </summary>
    /// <returns>Null when it still had the profile after that time.</returns>
    public static async Task<ProfileLock?> TakeOnceFreeAsync(string profileFolder, TimeSpan longestWait)
    {
        var tries = longestWait / BetweenTries;
        for (var i = 0; i < tries; i++)
        {
            if (TryTake(profileFolder) is { } taken)
                return taken;

            await Task.Delay(BetweenTries);
        }

        return TryTake(profileFolder);
    }

    public void Dispose() => _file.Dispose();
}
