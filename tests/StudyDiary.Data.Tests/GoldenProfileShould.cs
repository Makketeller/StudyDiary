// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using System.Text.Json.Nodes;

namespace StudyDiary.Data.Tests;

/// <summary>
/// One diary per released version, written by that version and never
/// changed since. Every one must open forever: this is what proves the
/// migration policy (DESIGN §7). Releasing adds a folder and no code.
/// </summary>
public class GoldenProfileShould : IDisposable
{
    private static readonly string GoldenFolder =
        Path.Combine(AppContext.BaseDirectory, "Golden");

    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // A copy, so no test can write to the golden files.
    private readonly string _folder =
        Directory.CreateTempSubdirectory("studydiary-golden-").FullName;

    private readonly ManualTimeProvider _clock = new(Now);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    public static TheoryData<string> Releases() =>
        new(Directory.GetDirectories(GoldenFolder).Select(path => Path.GetFileName(path)).Order());

    private void CopyTheProfileOf(string release)
    {
        var golden = Path.Combine(GoldenFolder, release);
        foreach (var file in Directory.GetFiles(golden, "*", SearchOption.AllDirectories))
        {
            var copy = Path.Combine(_folder, Path.GetRelativePath(golden, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    // None before 0.11.0.
    private static string[] ImagesOf(string release) => FilesIn(release, "attachments");

    // None before 0.13.0.
    private static string[] PdfsOf(string release) => FilesIn(release, "papers");

    private static string[] FilesIn(string release, string name)
    {
        var folder = Path.Combine(GoldenFolder, release, name);
        return Directory.Exists(folder) ? Directory.GetFiles(folder) : [];
    }

    private async Task<IProfileStore> OpenAsync()
    {
        var outcome = await JsonEntryStore.OpenAsync(_folder, _clock);
        return Assert.IsType<OpenOutcome.Opened>(outcome).Store;
    }

    // The file's entries as plain JSON, read without any of the app's code.
    private JsonArray EntriesOnDisk() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(_folder, "payload.json")))!
            ["entries"]!.AsArray();

    // Always empty before 0.12.0.
    private JsonArray PostsOnDisk() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(_folder, "payload.json")))!
            ["dayLogs"]!.AsArray();

    // Missing before 0.13.0.
    private JsonArray PapersOnDisk() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(_folder, "payload.json")))!
            ["papers"]?.AsArray() ?? [];

    private static void AssertMatches(JsonNode? onDisk, Entry entry)
    {
        Assert.NotNull(onDisk);
        Assert.Equal((Guid)onDisk["id"]!, entry.Id);
        Assert.Equal((string?)onDisk["title"], entry.Title);
        Assert.Equal((string?)onDisk["body"], entry.Body);
        Assert.Equal((string?)onDisk["createdOn"], entry.CreatedOn.ToString("yyyy-MM-dd"));
        Assert.Equal((DateTimeOffset)onDisk["createdAt"]!, entry.CreatedAt);
        Assert.Equal((DateTimeOffset?)onDisk["modifiedAt"], entry.ModifiedAt);
        Assert.Equal(
            onDisk["tags"]?.AsArray().Select(tag => (string?)tag) ?? [],
            entry.Tags.Select(tag => tag.Name));
        Assert.Equal((int)onDisk["reviewState"]!["box"]!, entry.ReviewState.Box);
        Assert.Equal(
            (string?)onDisk["reviewState"]!["enteredOn"],
            entry.ReviewState.EnteredOn.ToString("yyyy-MM-dd"));
        AssertMatches(onDisk["source"], entry.Source);
    }

    // Null for none, and missing before 0.13.0.
    private static void AssertMatches(JsonNode? onDisk, Source? source)
    {
        Assert.Equal(onDisk is null, source is null);
        Assert.Equal((Guid?)onDisk?["paperId"], source?.PaperId);
        Assert.Equal((string?)onDisk?["paperName"], source?.PaperName);
        Assert.Equal((int?)onDisk?["page"], source?.Page);
        Assert.Equal((bool?)onDisk?["isAnswer"], source?.IsAnswer);
    }

    private static void AssertMatches(JsonNode? onDisk, DayLog post)
    {
        Assert.NotNull(onDisk);
        Assert.Equal((Guid)onDisk["id"]!, post.Id);
        Assert.Equal((string?)onDisk["body"], post.Body);
        Assert.Equal((string?)onDisk["createdOn"], post.CreatedOn.ToString("yyyy-MM-dd"));
        Assert.Equal((DateTimeOffset)onDisk["createdAt"]!, post.CreatedAt);
        Assert.Equal((DateTimeOffset?)onDisk["modifiedAt"], post.ModifiedAt);
    }

    private static void AssertMatches(JsonNode? onDisk, Paper paper)
    {
        Assert.NotNull(onDisk);
        Assert.Equal((Guid)onDisk["id"]!, paper.Id);
        Assert.Equal((string?)onDisk["title"], paper.Title);
        Assert.Equal((string?)onDisk["bibtex"], paper.BibTeX);
        Assert.Equal((string?)onDisk["pdf"]?["file"], paper.Pdf?.Name);
        Assert.Equal((string?)onDisk["pdf"]?["label"], paper.Pdf?.Label);
        Assert.Equal((DateTimeOffset)onDisk["addedAt"]!, paper.AddedAt);
    }

    [Theory]
    [MemberData(nameof(Releases))]
    public async Task OpenWithEveryEntryAsItWasWritten(string release)
    {
        CopyTheProfileOf(release);
        var onDisk = EntriesOnDisk();

        var entries = await (await OpenAsync()).GetAllAsync();

        Assert.NotEmpty(entries);
        Assert.Equal(onDisk.Count, entries.Count);
        for (var i = 0; i < entries.Count; i++)
            AssertMatches(onDisk[i], entries[i]);
    }

    // The upgrade itself: this version's first save rewrites the whole file,
    // and must lose neither an entry nor a review.
    [Theory]
    [MemberData(nameof(Releases))]
    public async Task KeepEverythingThroughItsFirstSave(string release)
    {
        CopyTheProfileOf(release);
        var before = EntriesOnDisk();
        var store = await OpenAsync();

        await store.AddAsync(Entry.Create("New", "", new DateOnly(2030, 1, 1), Now));

        var after = EntriesOnDisk();
        var entries = await (await OpenAsync()).GetAllAsync();
        Assert.Equal(before.Count + 1, entries.Count);
        for (var i = 0; i < before.Count; i++)
        {
            AssertMatches(before[i], entries[i]);
            Assert.True(JsonNode.DeepEquals(
                before[i]!["reviewHistory"], after[i]!["reviewHistory"]));
        }
    }

    [Theory]
    [MemberData(nameof(Releases))]
    public async Task KeepEveryLogPostThroughItsFirstSave(string release)
    {
        CopyTheProfileOf(release);
        var before = PostsOnDisk();
        var store = await OpenAsync();

        await store.AddAsync(Entry.Create("New", "", new DateOnly(2030, 1, 1), Now));

        var posts = await (await OpenAsync()).GetDayLogsAsync();
        Assert.Equal(before.Count, posts.Count);
        for (var i = 0; i < before.Count; i++)
            AssertMatches(before[i], posts[i]);
    }

    [Theory]
    [MemberData(nameof(Releases))]
    public async Task KeepEveryImageThroughItsFirstSave(string release)
    {
        CopyTheProfileOf(release);
        var store = await OpenAsync();

        await store.AddAsync(Entry.Create("New", "", new DateOnly(2030, 1, 1), Now));

        var entries = await store.GetAllAsync();
        var posts = await store.GetDayLogsAsync();
        Assert.Equal(
            ImagesOf(release).Select(Path.GetFileName).Order(),
            entries.SelectMany(AttachmentName.In)
                .Concat(posts.SelectMany(post => AttachmentName.In(post.Body)))
                .Order());
        foreach (var image in ImagesOf(release))
        {
            using var kept = new MemoryStream();
            using (var file = store.Attachments.Open(Path.GetFileName(image))!)
                file.CopyTo(kept);
            Assert.Equal(File.ReadAllBytes(image), kept.ToArray());
        }
    }

    [Theory]
    [MemberData(nameof(Releases))]
    public async Task KeepEveryPaperThroughItsFirstSave(string release)
    {
        CopyTheProfileOf(release);
        var before = PapersOnDisk();
        var store = await OpenAsync();

        await store.AddAsync(Entry.Create("New", "", new DateOnly(2030, 1, 1), Now));

        var reopened = await OpenAsync();
        var papers = await reopened.GetPapersAsync();
        Assert.Equal(before.Count, papers.Count);
        for (var i = 0; i < before.Count; i++)
            AssertMatches(before[i], papers[i]);

        Assert.Equal(
            PdfsOf(release).Select(Path.GetFileName).Order(),
            papers.Select(paper => paper.Pdf?.Name).OfType<string>().Order());
        foreach (var pdf in PdfsOf(release))
            Assert.Equal(File.ReadAllBytes(pdf), File.ReadAllBytes(reopened.PaperFiles.Find(Path.GetFileName(pdf))!));
    }
}
