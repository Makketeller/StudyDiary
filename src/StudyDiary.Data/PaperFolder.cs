// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.RegularExpressions;

namespace StudyDiary.Data;

/// <summary>
/// The <c>papers/</c> folder of one profile (DESIGN §7), whose files have names
/// such as <c>a3f2c9d1b07e.pdf</c>.
/// </summary>
internal sealed partial class PaperFolder(string profileFolder) : IPaperFiles
{
    // Some programs write a line or two before the PDF itself, and viewers
    // look for it this far.
    private const int LongestStart = 1024;

    private readonly string _folder = Path.Combine(profileFolder, DataLayout.PapersFolderName);

    [GeneratedRegex(@"\A[0-9a-f]{12}\.pdf\z")]
    private static partial Regex Pattern();

    public static bool IsName(string name) => Pattern().IsMatch(name);

    public Task<string?> AddAsync(Stream pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        return NewFile.KeepAsync(
            _folder, pdf, LongestStart, start => start.Span.IndexOf("%PDF-"u8) >= 0 ? ".pdf" : null);
    }

    public string? Find(string name)
    {
        if (!IsName(name))
            throw new ArgumentException($"'{name}' is not a paper's file name.", nameof(name));

        var path = Path.Combine(_folder, name);
        return File.Exists(path) ? path : null;
    }
}
