// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The <c>attachments/</c> folder of one profile (DESIGN §7).
/// </summary>
internal sealed class AttachmentFolder(string profileFolder) : IAttachments
{
    // As many bytes as it takes to know every kind below.
    private const int SignatureLength = 12;

    private readonly string _folder = Path.Combine(profileFolder, DataLayout.AttachmentsFolderName);

    public async Task<string?> AddAsync(Stream image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var start = new byte[SignatureLength];
        var length = await image.ReadAtLeastAsync(start, SignatureLength, throwOnEndOfStream: false);
        if (ExtensionFor(start.AsSpan(0, length)) is not { } extension)
            return null;

        DiskSteps.CreateFolder(_folder);

        string name;
        do
            name = AttachmentName.New(extension);
        while (File.Exists(Path.Combine(_folder, name)));

        // Under its own name only once it is whole, like everything else.
        var target = Path.Combine(_folder, name);
        var temp = target + DataLayout.TempFileSuffix;
        try
        {
            await DiskSteps.WriteAsync(temp, async file =>
            {
                await file.WriteAsync(start.AsMemory(0, length));
                await image.CopyToAsync(file);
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

    public Stream? Open(string name)
    {
        if (!AttachmentName.IsOne(name))
            throw new ArgumentException($"'{name}' is not an attachment's name.", nameof(name));

        try
        {
            return File.OpenRead(Path.Combine(_folder, name));
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    // By how the file begins, and not by its name: a name can be wrong, and an
    // image pasted from the clipboard has none.
    private static string? ExtensionFor(ReadOnlySpan<byte> start)
    {
        if (start.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G']))
            return ".png";
        if (start.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return ".jpg";
        if (start.StartsWith("GIF8"u8))
            return ".gif";
        if (start.StartsWith("RIFF"u8) && start.EndsWith("WEBP"u8))
            return ".webp";
        return start.StartsWith("BM"u8) ? ".bmp" : null;
    }
}
