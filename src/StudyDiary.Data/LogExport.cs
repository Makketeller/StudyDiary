// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using System.Globalization;
using System.Text;

namespace StudyDiary.Data;

/// <summary>
/// The daily log as text files, one for each day. In a folder of its own and
/// never among the exported entries, which are the easiest thing in the app
/// to hand to someone else (DESIGN §7).
/// </summary>
internal static class LogExport
{
    public static async Task<string> WriteAsync(
        string chosenFolder, IEnumerable<DayLog> posts, IAttachments attachments, TimeProvider clock)
    {
        var folder = MarkdownExport.MakeFolder(chosenFolder, "StudyDiary daily log", clock);

        foreach (var day in posts.GroupBy(post => post.CreatedOn))
        {
            foreach (var post in day)
                await MarkdownExport.CopyImagesAsync(AttachmentName.In(post.Body), attachments, folder);

            var name = day.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".md";
            await DiskSteps.WriteAsync(
                Path.Combine(folder, name), Encoding.UTF8.GetBytes(TextOf(day.Key, day)));
        }

        return folder;
    }

    internal static string TextOf(DateOnly day, IEnumerable<DayLog> posts)
    {
        var parts = new List<string>
        {
            "# " + day.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture),
        };

        foreach (var post in posts.OrderBy(post => post.CreatedAt))
        {
            parts.Add("## " + post.CreatedAt.ToString("HH:mm", CultureInfo.InvariantCulture));
            parts.Add(post.Body);
        }

        return string.Join("\n\n", parts) + "\n";
    }
}
