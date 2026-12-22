// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The addresses an entry may link to: what a browser or a mail program opens,
/// and nothing else. An entry can be pasted from anywhere, and a click must
/// not start a file on this computer (DESIGN §9).
/// </summary>
internal static partial class WebAddress
{
    // "example.org/page": names with full stops between them, then the page.
    [GeneratedRegex(@"^[\p{L}\p{N}-]+(\.[\p{L}\p{N}-]+)*\.\p{L}{2,}(:\d+)?([/?#]|$)")]
    private static partial Regex WithoutScheme();

    [GeneratedRegex(@"^[^\s@/:]+@[^\s@/:]+\.\p{L}{2,}$")]
    private static partial Regex Mail();

    /// <summary>
    /// The address, or null for text that is none. The "https://" may be
    /// missing, as in a browser.
    /// </summary>
    public static Uri? Read(string? text)
    {
        text = text?.Trim() ?? "";
        if (text.Any(char.IsWhiteSpace))
            return null;

        if (Mail().IsMatch(text))
            text = "mailto:" + text;
        else if (WithoutScheme().IsMatch(text))
            text = "https://" + text;

        return Uri.TryCreate(text, UriKind.Absolute, out var address)
            && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeMailto)
                ? address
                : null;
    }
}
