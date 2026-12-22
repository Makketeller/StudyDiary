// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// Every step that changes the disk goes through here, one method per step
/// (ARCHITECTURE). That gives the retry for a briefly held file one home,
/// and lets the tests stop the app at each step in turn.
/// </summary>
internal static class DiskSteps
{
    // How long to wait before each new try when another program, usually
    // antivirus or indexing, holds a file: under two seconds in all.
    private static readonly int[] RetryWaitsInMilliseconds = [50, 100, 200, 400, 800];

    internal delegate void Step(string path, bool writesContent);

    /// <summary>
    /// Called with the path about to change, before every step, and whether
    /// the step fills a file, which can stop halfway. Set only by tests, which throw from it to stand in for the app dying there. An
    /// <see cref="AsyncLocal{T}"/> belongs to one flow of calls, so tests
    /// running side by side never see each other's.
    /// </summary>
    internal static AsyncLocal<Step?> BeforeEachStep { get; } = new();

    /// <summary>
    /// Writes a whole file and flushes it to disk before returning: the
    /// rename after it must never point at bytes still in memory
    /// (ARCHITECTURE).
    /// </summary>
    public static Task WriteAsync(string path, ReadOnlyMemory<byte> bytes) =>
        WriteAsync(path, async file => await file.WriteAsync(bytes));

    /// <inheritdoc cref="WriteAsync(string, ReadOnlyMemory{byte})"/>
    public static async Task WriteAsync(string path, Func<Stream, Task> fill)
    {
        BeforeEachStep.Value?.Invoke(path, writesContent: true);

        // Closed by the using before anything renames it: Windows will not
        // rename a file that is open.
        await using var file = new FileStream(path, FileMode.Create, FileAccess.Write);
        await fill(file);
        file.Flush(flushToDisk: true);
    }

    public static void Copy(string from, string to)
    {
        BeforeEachStep.Value?.Invoke(to, writesContent: true);
        File.Copy(from, to);
    }

    /// <summary>
    /// Renames <paramref name="from"/> over <paramref name="to"/>, waiting
    /// briefly and trying again while another program holds either.
    /// </summary>
    public static async Task ReplaceAsync(string from, string to)
    {
        BeforeEachStep.Value?.Invoke(to, writesContent: false);

        foreach (var wait in RetryWaitsInMilliseconds)
        {
            try
            {
                File.Move(from, to, overwrite: true);
                return;
            }
            // Windows reports a held file as either of these. A missing file
            // or folder is an IOException too, but waiting never cures it.
            catch (Exception e) when (e is UnauthorizedAccessException
                or (IOException and not FileNotFoundException and not DirectoryNotFoundException))
            {
                await Task.Delay(wait);
            }
        }

        // The last try, whose failure is the caller's to hear about.
        File.Move(from, to, overwrite: true);
    }

    public static void CreateFolder(string folder)
    {
        BeforeEachStep.Value?.Invoke(folder, writesContent: false);
        Directory.CreateDirectory(folder);
    }

    /// <summary>
    /// Deletes one of the app's own outdated copies, a file or a folder. One
    /// that another program holds is left for the next time: the save or
    /// backup it follows has already succeeded.
    /// </summary>
    public static void DeleteOutdated(string path)
    {
        BeforeEachStep.Value?.Invoke(path, writesContent: false);

        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
            else
                File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
