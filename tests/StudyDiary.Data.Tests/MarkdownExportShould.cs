// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.Data.Tests;

public class MarkdownExportShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private AttachmentFolder Attachments => new(_profile.Folder);

    private static Entry Titled(string title, string body = "A body.") =>
        Entry.Create(title, body, new DateOnly(2026, 12, 22), TestProfile.Start);

    private static string TextOf(Entry entry, params Paper[] papers) =>
        MarkdownExport.TextOf(entry, papers.ToDictionary(paper => paper.Id));

    private async Task<string[]> ExportedNamesAsync(params Entry[] entries)
    {
        var folder = await MarkdownExport.WriteAsync(_profile.Chosen, entries, [], Attachments, _profile.Clock);
        return [.. Directory.GetFiles(folder).Select(path => Path.GetFileName(path)).Order()];
    }

    [Fact]
    public void WriteTheTitleDateTagsAndBody()
    {
        var entry = Titled("Bloch's theorem", "Line one\n\n$e^{ikR}$");
        entry.SetTags([new Tag("physics"), new Tag("exam-january")]);

        Assert.Equal(
            "# Bloch's theorem\n\n2026-12-22\n\n#physics #exam-january\n\nLine one\n\n$e^{ikR}$\n",
            TextOf(entry));
    }

    [Fact]
    public void NameTheSource()
    {
        var paper = TestProfile.APaper();
        var entry = Titled("Q", "A");

        entry.SetSource(Source.From(paper.Id, page: 3));
        Assert.Equal("# Q\n\n2026-12-22\n\nSource: Author 2024, Edge transport, p. 3\n\nA\n", TextOf(entry, paper));

        entry.SetSource(Source.FromDeleted("Author 2024, Edge transport"));
        Assert.Contains("\n\nSource: Author 2024, Edge transport\n\n", TextOf(entry));
    }

    [Fact]
    public void LeaveOutWhatAnEntryDoesNotHave() =>
        Assert.Equal("2026-12-22\n\nOnly a body\n", TextOf(Titled("", "Only a body")));

    [Fact]
    public void PutATitleOfSeveralLinesOnOne() =>
        Assert.StartsWith(
            "# What is a phonon?\n", TextOf(Titled("What is\na phonon?")));

    [Theory]
    [InlineData("What is E/k?", "2026-12-22 What is E-k-")]
    [InlineData("Etc.", "2026-12-22 Etc")]
    [InlineData("a\nb\tc", "2026-12-22 a b c")]
    [InlineData("Värmeledning", "2026-12-22 Värmeledning")]
    public void NameAFileThatEverySystemAccepts(string title, string expected) =>
        Assert.Equal(expected, MarkdownExport.NameFor(Titled(title)));

    [Fact]
    public void NameAnUntitledEntryByItsBody() =>
        Assert.Equal("2026-12-22 Only a body", MarkdownExport.NameFor(Titled("", "Only a body")));

    [Fact]
    public void NameAFileByTheLabelOfAnImage() =>
        Assert.Equal(
            "2026-12-22 What is plot.png",
            MarkdownExport.NameFor(Titled("What is ![plot.png](a3f2c9d1b07e.png)")));

    [Fact]
    public void ShortenALongNameWithoutSplittingACharacter()
    {
        var name = MarkdownExport.NameFor(Titled(new string('a', 59) + "😀 and more"));

        Assert.Equal("2026-12-22 " + new string('a', 59), name);
    }

    [Fact]
    public async Task GiveEntriesOfOneNameAFileEach() =>
        Assert.Equal(
            ["2026-12-22 PHONONS_2.md", "2026-12-22 Phonons.md", "2026-12-22 phonons_3.md"],
            (await ExportedNamesAsync(Titled("Phonons"), Titled("PHONONS"), Titled("phonons")))
                .Order(StringComparer.Ordinal));

    [Fact]
    public async Task WriteEachExportToANewFolder()
    {
        var first = await MarkdownExport.WriteAsync(_profile.Chosen, [Titled("One")], [], Attachments, _profile.Clock);
        var second = await MarkdownExport.WriteAsync(_profile.Chosen, [Titled("Two")], [], Attachments, _profile.Clock);

        Assert.NotEqual(first, second);
        Assert.Single(Directory.GetFiles(first));
    }

    [Fact]
    public async Task ExportEveryEntryOfADiary()
    {
        var store = await _profile.CreateWithAsync("Phonons", "Magnons");

        var folder = await store.ExportAsync(_profile.Chosen);

        Assert.Equal(2, Directory.GetFiles(folder, "*.md").Length);
    }

    [Fact]
    public async Task ExportOnlyTheEntriesAskedFor()
    {
        var store = await _profile.CreateWithAsync("Phonons", "Magnons");
        var phonons = (await store.GetAllAsync()).Single(entry => entry.Title == "Phonons");

        var folder = await store.ExportAsync(_profile.Chosen, new HashSet<Guid> { phonons.Id });

        Assert.EndsWith("Phonons.md", Assert.Single(Directory.GetFiles(folder)));
    }

    // Beside the text, where the name in it finds them.
    [Fact]
    public async Task PutTheImagesOfAnEntryBesideItsText()
    {
        var (used, unused) = (await _profile.AddImageAsync(), await _profile.AddImageAsync());
        const string missing = "a3f2c9d1b07e.png";
        var entry = Titled("Phonons", $"![plot]({used})\n![gone]({missing})\n![again]({used})");

        var names = await ExportedNamesAsync(entry);

        Assert.Equal(new[] { "2026-12-22 Phonons.md", used }.Order(), names);
        Assert.DoesNotContain(unused, names);
    }

    [Fact]
    public async Task FindTheImagesOfATitleToo()
    {
        var image = await _profile.AddImageAsync();

        Assert.Contains(image, await ExportedNamesAsync(Titled($"What is this? ![plot]({image})")));
    }

    [Fact]
    public async Task NotCreateAMissingFolder()
    {
        var missing = Path.Combine(_profile.Chosen, "stick");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => MarkdownExport.WriteAsync(missing, [Titled("One")], [], Attachments, _profile.Clock));

        Assert.False(Directory.Exists(missing));
    }
}
