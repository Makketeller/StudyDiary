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
/// A profile's two files as read, before anything has judged them. They
/// travel together because a header describes only the payload beside it
/// (DESIGN §7).
/// </summary>
internal sealed record ProfileFiles(byte[] Header, byte[] Payload)
{
    /// <exception cref="RefusedFileException">Either file is missing.</exception>
    public static async Task<ProfileFiles> ReadAsync(string headerPath, string payloadPath) =>
        new(await ReadFileAsync(headerPath), await ReadFileAsync(payloadPath));

    /// <inheritdoc cref="ReadAsync(string, string)"/>
    public static Task<ProfileFiles> ReadAsync(string folder) =>
        ReadAsync(DataLayout.HeaderPath(folder), DataLayout.PayloadPath(folder));

    // A missing file is damage like any other (ARCHITECTURE), so it becomes
    // the same refusal, named for the file, rather than a second signal.
    private static async Task<byte[]> ReadFileAsync(string filePath)
    {
        try
        {
            return await File.ReadAllBytesAsync(filePath);
        }
        catch (FileNotFoundException e)
        {
            throw Missing(filePath, e);
        }
    }

    internal static RefusedFileException Missing(string filePath, Exception? inner = null) =>
        new(filePath, new JsonException(
            $"{filePath} is missing.", path: null, lineNumber: null,
            bytePositionInLine: null, innerException: inner));
}
