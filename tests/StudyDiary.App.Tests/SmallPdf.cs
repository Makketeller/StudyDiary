// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Globalization;
using System.Text;

namespace StudyDiary.App.Tests;

/// <summary>
/// Writes a small PDF by hand, so that no file has to be kept beside the tests.
/// Its text is in Helvetica, which every reader brings.
/// </summary>
internal static class SmallPdf
{
    /// <summary>A page of 300 by 400 points.</summary>
    /// <param name="content">What it draws, in a PDF's own words. The origin is at the bottom left.</param>
    /// <param name="more">More about the page, such as "/Rotate 90".</param>
    public sealed record Page(string content, string more = "");

    /// <summary>Lines of ten-point text, 12 points apart, the first 50 points from the top left.</summary>
    public static Page Text(params string[] lines) => new(
        "BT /F 10 Tf 12 TL 50 342 Td " + string.Join(' ', lines.Select(line => $"({line}) Tj T*")) + " ET");

    /// <summary>The number of a page's object, for something that points to it.</summary>
    public static int NumberOf(int page) => 2 + 2 * page;

    public static byte[] Write(params Page[] pages) => Write(pages, "");

    /// <param name="catalog">More about the whole, such as "/Outlines 6 0 R".</param>
    /// <param name="more">Other objects. The first comes after the last page's two.</param>
    public static byte[] Write(Page[] pages, string catalog, params string[] more)
    {
        var parts = new List<string>
        {
            $"<< /Type /Catalog /Pages 2 0 R {catalog} >>",
            $"<< /Type /Pages /Count {pages.Length} /Kids [{string.Join(' ', pages.Select((_, i) => $"{4 + 2 * i} 0 R"))}] >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        };
        for (var i = 0; i < pages.Length; i++)
        {
            parts.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 400] /Contents {5 + 2 * i} 0 R "
                + $"/Resources << /Font << /F 3 0 R >> >> {pages[i].more} >>");
            parts.Add($"<< /Length {pages[i].content.Length} >>\nstream\n{pages[i].content}\nendstream");
        }

        parts.AddRange(more);

        var file = new StringBuilder("%PDF-1.4\n");
        var places = new List<int>();
        for (var i = 0; i < parts.Count; i++)
        {
            places.Add(file.Length);
            file.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{parts[i]}\nendobj\n");
        }

        var table = file.Length;
        file.Append(CultureInfo.InvariantCulture, $"xref\n0 {parts.Count + 1}\n0000000000 65535 f \n");
        foreach (var place in places)
            file.Append(CultureInfo.InvariantCulture, $"{place:D10} 00000 n \n");
        file.Append(CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {parts.Count + 1} /Root 1 0 R >>\nstartxref\n{table}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(file.ToString());
    }
}
