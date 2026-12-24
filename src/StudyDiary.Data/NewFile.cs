// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Security.Cryptography;

namespace StudyDiary.Data;

/// <summary>
/// Keeps a file the user gave the app, under a name of the app's own: twelve
/// random hexadecimal digits and an extension.
/// </summary>
internal static class NewFile
{
    private const int RandomBytes = 6;

    /// <param name="startLength">How much of its beginning tells what it is.</param>
    /// <param name="extensionFor">
    /// The extension for a file that begins like this, or null to refuse it.
    /// </param>
    /// <returns>The new name, or null when the file is refused.</returns>
    public static async Task<string?> KeepAsync(
        string folder, Stream content, int startLength, Func<ReadOnlyMemory<byte>, string?> extensionFor)
    {
        var start = new byte[startLength];
        var length = await content.ReadAtLeastAsync(start, startLength, throwOnEndOfStream: false);
        if (extensionFor(start.AsMemory(0, length)) is not { } extension)
            return null;

        DiskSteps.CreateFolder(folder);

        string name;
        do
            name = NewName(extension);
        while (File.Exists(Path.Combine(folder, name)));

        // Under its own name only once it is whole, like everything else.
        var target = Path.Combine(folder, name);
        var temp = target + DataLayout.TempFileSuffix;
        try
        {
            await DiskSteps.WriteAsync(temp, async file =>
            {
                await file.WriteAsync(start.AsMemory(0, length));
                await content.CopyToAsync(file);
            });
            await DiskSteps.ReplaceAsync(temp, target);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            DiskSteps.DeleteOutdated(temp);
            throw;
        }

        return name;
    }

    private static string NewName(string extension) =>
        Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(RandomBytes)) + extension;
}
