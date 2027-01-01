// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Security.Cryptography;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// Copies and deletes Inse's own file. A program can't move itself while it
/// runs, not on Windows at least. So it copies itself, and the copy deletes
/// the file it came from once that has ended (ARCHITECTURE).
/// </summary>
internal static class ProgramFile
{
    // How long to wait before each new try when something holds a file: a
    // program that is still ending, or a virus scanner. Some ten seconds in all.
    private static readonly int[] RetryWaitsInMilliseconds = [50, 100, 200, 400, 800, 1600, 3200, 3200];

    // How many of them a copy waits for, with someone watching.
    private const int RetriesWhenCopying = 5;

    // The name of an assembly inside every version, those called StudyDiary too.
    private static ReadOnlySpan<byte> Mark => "StudyDiary.Domain"u8;

    /// <summary>What the file is called wherever the app puts it.</summary>
    public static string Name => OperatingSystem.IsWindows() ? "Inse.exe" : "Inse";

    /// <summary>
    /// Puts a copy of the program at <paramref name="target"/>, in place of an
    /// older one. Whatever stops it, what was there stays whole.
    /// </summary>
    /// <exception cref="IOException">It can't be done, or something else has the name.</exception>
    /// <exception cref="UnauthorizedAccessException">The system said no.</exception>
    public static async Task CopyAsync(string program, string target)
    {
        if (Directory.Exists(target) || (File.Exists(target) && !await IsInseAsync(target)))
            throw new IOException($"Something else in that folder is called {Path.GetFileName(target)}.");
        if (await AreTheSameAsync(program, target))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var unfinished = target + ".new";
        try
        {
            await using (var from = OpenToRead(program))
            await using (var to = new FileStream(unfinished, NewProgram()))
            {
                await from.CopyToAsync(to);
                // Before it takes the place of a whole one.
                to.Flush(flushToDisk: true);
            }

            await TryAsync(() => File.Move(unfinished, target, overwrite: true), RetriesWhenCopying);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            DeleteIfPossible(unfinished);
            throw;
        }
    }

    /// <summary>
    /// Deletes the file that <paramref name="program"/>, which is running, was
    /// copied from. Only that: a file that is not the same to the last byte is
    /// left.
    /// </summary>
    /// <returns>False when it is still there.</returns>
    public static async Task<bool> DeleteFormerAsync(string former, string program)
    {
        var leaving = former + ".old";
        try
        {
            if (!File.Exists(former))
                return true;
            if (!await AreTheSameAsync(former, program))
                return false;

            // Two paths can lead to one file, by a link or a mapped drive. If
            // the program's own file goes when this one does, it is the same.
            await TryAsync(() => File.Move(former, leaving), RetryWaitsInMilliseconds.Length);
            if (!File.Exists(program))
            {
                File.Move(leaving, former);
                return true;
            }

            await TryAsync(() => File.Delete(leaving), RetryWaitsInMilliseconds.Length);
            return true;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            // Under its own name again, for whoever looks for it.
            if (File.Exists(leaving) && !File.Exists(former))
                MoveIfPossible(leaving, former);
            return false;
        }
    }

    /// <summary>
    /// The path with every link on the way followed, so that two paths to one
    /// file can be compared.
    /// </summary>
    public static string RealPath(string path)
    {
        path = Path.GetFullPath(path);
        if (Path.GetDirectoryName(path) is not { } folder)
            return path;

        var real = Path.Combine(RealPath(folder), Path.GetFileName(path));
        try
        {
            FileSystemInfo item = Directory.Exists(real) ? new DirectoryInfo(real) : new FileInfo(real);
            return item.ResolveLinkTarget(returnFinalTarget: true) is { } target ? RealPath(target.FullName) : real;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return real;
        }
    }

    /// <summary>Whether a file is Inse, of whatever version.</summary>
    public static async Task<bool> IsInseAsync(string file)
    {
        await using var stream = OpenToRead(file);
        var buffer = new byte[1 << 20];
        var kept = 0;
        while (await stream.ReadAsync(buffer.AsMemory(kept)) is > 0 and var read)
        {
            var filled = kept + read;
            if (buffer.AsSpan(0, filled).IndexOf(Mark) >= 0)
                return true;

            // The mark may lie across two readings.
            kept = Math.Min(filled, Mark.Length - 1);
            buffer.AsSpan(filled - kept, kept).CopyTo(buffer);
        }

        return false;
    }

    private static async Task<bool> AreTheSameAsync(string one, string other)
    {
        if (!File.Exists(one) || !File.Exists(other) || new FileInfo(one).Length != new FileInfo(other).Length)
            return false;

        return await HashAsync(one) == await HashAsync(other);
    }

    private static async Task<string> HashAsync(string file)
    {
        await using var stream = OpenToRead(file);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream));
    }

    // Others may do with it what they like: it is likely the running program.
    private static FileStream OpenToRead(string file) =>
        new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static FileStreamOptions NewProgram()
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        // Linux starts a file only when it is allowed to be run.
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
                | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
        }

        return options;
    }

    private static async Task TryAsync(Action step, int retries)
    {
        foreach (var wait in RetryWaitsInMilliseconds.Take(retries))
        {
            try
            {
                step();
                return;
            }
            catch (Exception e) when (OutsideFailure.Is(e))
            {
                await Task.Delay(wait);
            }
        }

        // The last try, whose failure is the caller's to hear about.
        step();
    }

    private static void DeleteIfPossible(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    private static void MoveIfPossible(string from, string to)
    {
        try
        {
            File.Move(from, to);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
