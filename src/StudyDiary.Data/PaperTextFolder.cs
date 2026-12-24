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
/// Keeps the text of each PDF in a file of its own, beside the profiles and so
/// in no backup (DESIGN §9). Whatever is wrong with one, it is made again.
/// </summary>
internal sealed class PaperTextFolder(string profileFolder) : IPaperTexts
{
    /// <summary>
    /// Raised when the app reads pages better than before, so that what older
    /// versions took out is taken out again.
    /// </summary>
    internal const int CurrentVersion = 4;

    private const string Suffix = ".json";

    private readonly string _papers = Path.Combine(profileFolder, DataLayout.PapersFolderName);
    private readonly string _folder = DataLayout.PaperTextFolder(profileFolder);

    public async Task<IReadOnlyList<string>?> ReadAsync(string pdfName)
    {
        try
        {
            var kept = JsonSerializer.Deserialize(
                await File.ReadAllBytesAsync(PathOf(pdfName)), StudyDiaryJson.Context.PaperTextDto);

            return kept is { Version: CurrentVersion } && kept.PdfBytes == SizeOf(pdfName) && !kept.Pages.Contains(null!)
                ? kept.Pages
                : null;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public async Task KeepAsync(string pdfName, IReadOnlyList<string> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        var target = PathOf(pdfName);
        var text = new PaperTextDto
        {
            Version = CurrentVersion,
            PdfBytes = SizeOf(pdfName),
            Pages = [.. pages],
        };

        var temp = target + DataLayout.TempFileSuffix;
        DiskSteps.CreateFolder(_folder);
        await DiskSteps.WriteAsync(
            temp, JsonSerializer.SerializeToUtf8Bytes(text, StudyDiaryJson.Context.PaperTextDto));
        await DiskSteps.ReplaceAsync(temp, target);
    }

    public void KeepOnly(IReadOnlySet<string> pdfNames)
    {
        ArgumentNullException.ThrowIfNull(pdfNames);

        if (!Directory.Exists(_folder))
            return;

        // Only files with a name this class gives.
        foreach (var file in Directory.GetFiles(_folder, "*" + Suffix))
        {
            var pdfName = Path.GetFileNameWithoutExtension(file);
            if (PaperFolder.IsName(pdfName) && !pdfNames.Contains(pdfName))
                DiskSteps.DeleteOutdated(file);
        }
    }

    // a3f2c9d1b07e.pdf.json
    private string PathOf(string pdfName) => PaperFolder.IsName(pdfName)
        ? Path.Combine(_folder, pdfName + Suffix)
        : throw new ArgumentException($"'{pdfName}' is not a paper's file name.", nameof(pdfName));

    private long SizeOf(string pdfName) => new FileInfo(Path.Combine(_papers, pdfName)).Length;
}
