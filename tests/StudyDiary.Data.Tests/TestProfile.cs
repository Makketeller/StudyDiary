// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.Data.Tests;

/// <summary>
/// A temporary data folder laid out like the real one, for the tests that
/// reach beyond a profile's own folder. Deleted when disposed.
/// </summary>
internal sealed class TestProfile : IDisposable
{
    public static readonly DateTimeOffset Start =
        new(2026, 12, 22, 14, 30, 0, TimeSpan.FromHours(1));

    public TestProfile()
    {
        Root = Directory.CreateTempSubdirectory("studydiary-data-").FullName;
        Folder = Path.Combine(Root, "profiles", "default");
        Chosen = Directory.CreateDirectory(Path.Combine(Root, "chosen by the user")).FullName;
    }

    public string Root { get; }

    public string Folder { get; }

    /// <summary>An empty folder outside the profile, for backups and exports.</summary>
    public string Chosen { get; }

    public ManualTimeProvider Clock { get; } = new(Start);

    public string HeaderPath => Path.Combine(Folder, "profile.json");

    public string PayloadPath => Path.Combine(Folder, "payload.json");

    public string PreRestoreFolder => Path.Combine(Root, "profiles", "pre-restore", "default");

    public static Entry AnEntry(
        string title = "Bloch's theorem", string body = "ψ(r + R) = e^{ik·R} ψ(r)",
        Source? source = null) => new(
        Guid.NewGuid(), title, body,
        new DateOnly(2026, 10, 6), Start,
        new ReviewState(3, new DateOnly(2026, 10, 20)), Start.AddDays(15),
        [new Tag("chemistry"), new Tag("exam-january")], source);

    public Task<IProfileStore> CreateAsync() =>
        JsonEntryStore.CreateAsync(Folder, "Physics", Clock);

    /// <summary>A new diary holding one entry with each title, in order.</summary>
    public async Task<IProfileStore> CreateWithAsync(params string[] titles)
    {
        var store = await CreateAsync();
        foreach (var title in titles)
            await store.AddAsync(AnEntry(title));

        return store;
    }

    /// <summary>
    /// The bytes of an image as far as the app looks at them when it keeps one.
    /// </summary>
    public static byte[] AnImage(string rest = "pixels") =>
        [0x89, .. "PNG\r\n\x1a\n"u8, .. System.Text.Encoding.UTF8.GetBytes(rest)];

    /// <summary>Keeps an image in the profile and returns its name.</summary>
    public async Task<string> AddImageAsync(string rest = "pixels") =>
        await new AttachmentFolder(Folder).AddAsync(new MemoryStream(AnImage(rest)))
        ?? throw new InvalidOperationException("The image was refused.");

    /// <summary>The bytes of a PDF, as far as the app looks at them.</summary>
    public static byte[] APdf(string rest = "pages") =>
        [.. System.Text.Encoding.UTF8.GetBytes($"%PDF-1.7\n{rest}")];

    /// <summary>Keeps a PDF in the profile and returns what names it.</summary>
    public async Task<PdfFile> AddPdfAsync(string rest = "pages") => new(
        await new PaperFolder(Folder).AddAsync(new MemoryStream(APdf(rest)))
            ?? throw new InvalidOperationException("The PDF was refused."),
        "edge-transport.pdf");

    public static Paper APaper(PdfFile? pdf = null) => Paper.Create(
        "Edge transport",
        "@article{author2024edge, title = {Edge transport}, author = {Author, A. and Author, B.}, year = 2024}",
        pdf, Start);

    public string PaperPath(PdfFile pdf) => Path.Combine(Folder, "papers", pdf.Name);

    public string AttachmentPath(string name) => Path.Combine(Folder, "attachments", name);

    public async Task<OpenOutcome.Opened> OpenAsync() =>
        Assert.IsType<OpenOutcome.Opened>(await JsonEntryStore.OpenAsync(Folder, Clock));

    public static async Task<string[]> TitlesInAsync(IEntryStore store) =>
        [.. (await store.GetAllAsync()).Select(entry => entry.Title)];

    /// <summary>The titles in the diary as the app's next start finds it.</summary>
    public async Task<string[]> TitlesOnDiskAsync() =>
        await TitlesInAsync((await OpenAsync()).Store);

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
