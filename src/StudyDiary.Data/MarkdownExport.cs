// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using System.Globalization;
using System.Text;

namespace StudyDiary.Data;

/// <summary>
/// The readable export: one markdown file per entry, for reading without the
/// app (DESIGN §7). No box and no review history, and nothing reads it back.
/// </summary>
internal static class MarkdownExport
{
    // Long enough to recognise an entry by, short enough for every system's
    // limit on a file name.
    private const int LongestNameFromWords = 60;

    // Windows' list, used everywhere, so an export made on Linux can be
    // copied there. Control characters are refused as well.
    private const string ForbiddenInNames = "<>:\"/\\|?*";

    public static async Task<string> WriteAsync(
        string chosenFolder, IEnumerable<Entry> entries, IEnumerable<Paper> papers,
        IAttachments attachments, TimeProvider clock)
    {
        var folder = MakeFolder(chosenFolder, "StudyDiary export", clock);

        var byId = papers.ToDictionary(paper => paper.Id);

        // Without regard to capitals: on Windows and macOS, names that differ
        // only there are one file.
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries.OrderBy(entry => entry.CreatedAt))
        {
            await CopyImagesAsync(AttachmentName.In(entry), attachments, folder);

            var name = NameFor(entry);
            for (var counter = 2; !used.Add(name); counter++)
                name = $"{NameFor(entry)}_{counter}";

            await DiskSteps.WriteAsync(
                Path.Combine(folder, name + ".md"), Encoding.UTF8.GetBytes(TextOf(entry, byId)));
        }

        return folder;
    }

    // Beside the text, where the bare name in it finds them, so any program
    // that shows markdown shows them too. One that is missing here is missing
    // there, and the text still has what it was called.
    internal static async Task CopyImagesAsync(
        IEnumerable<string> names, IAttachments attachments, string folder)
    {
        foreach (var name in names)
        {
            var target = Path.Combine(folder, name);
            if (File.Exists(target))
                continue;

            await using var image = attachments.Open(name);
            if (image is not null)
                await DiskSteps.WriteAsync(target, file => image.CopyToAsync(file));
        }
    }

    internal static string TextOf(Entry entry, IReadOnlyDictionary<Guid, Paper> papers)
    {
        var parts = new List<string>();

        // A markdown heading is one line, and a title may be several.
        if (!string.IsNullOrWhiteSpace(entry.Title))
            parts.Add($"# {OnOneLine(entry.Title)}");

        parts.Add(Date(entry));

        if (entry.Tags.Length > 0)
            parts.Add(string.Join(' ', entry.Tags.Select(tag => $"#{tag.Name}")));

        if (entry.Source is { } source)
            parts.Add($"Source: {NameOf(source, papers)}{(source.Page is { } page ? $", p. {page}" : "")}");

        if (!string.IsNullOrWhiteSpace(entry.Body))
            parts.Add(entry.Body);

        return string.Join("\n\n", parts) + "\n";
    }

    // In full, since a folder of text files has no page for the paper.
    private static string NameOf(Source source, IReadOnlyDictionary<Guid, Paper> papers) =>
        OnOneLine(source.PaperId is { } id ? papers[id].FullName : source.PaperName!);

    internal static string NameFor(Entry entry)
    {
        var words = OnOneLine(AttachmentName.WithoutReferences(
            string.IsNullOrWhiteSpace(entry.Title) ? entry.Body : entry.Title));
        var safe = string.Concat(words.Select(c =>
            char.IsControl(c) || ForbiddenInNames.Contains(c) ? '-' : c));

        if (safe.Length > LongestNameFromWords)
        {
            // Not between the two halves of one character, such as an emoji.
            var end = char.IsHighSurrogate(safe[LongestNameFromWords - 1])
                ? LongestNameFromWords - 1
                : LongestNameFromWords;
            safe = safe[..end];
        }

        // Windows drops a full stop or a space at the end of a name.
        return $"{Date(entry)} {safe}".TrimEnd('.', ' ');
    }

    // A new folder every time, so no export writes over an earlier one.
    internal static string MakeFolder(string chosenFolder, string kind, TimeProvider clock)
    {
        if (!Directory.Exists(chosenFolder))
            throw new DirectoryNotFoundException($"The folder {chosenFolder} can't be found.");

        var name = kind + " "
            + clock.GetLocalNow().ToString(
                DataLayout.TimestampFormat, CultureInfo.InvariantCulture);
        var folder = Path.Combine(chosenFolder, name);

        for (var counter = 2; Directory.Exists(folder); counter++)
            folder = Path.Combine(chosenFolder, $"{name}_{counter}");

        DiskSteps.CreateFolder(folder);
        return folder;
    }

    private static string Date(Entry entry) =>
        entry.CreatedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string OnOneLine(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
