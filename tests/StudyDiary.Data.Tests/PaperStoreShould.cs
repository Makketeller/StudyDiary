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

/// <summary>Papers and sources through the JSON store and its files.</summary>
public class PaperStoreShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private async Task<IReadOnlyList<Paper>> PapersOnDiskAsync() =>
        await (await _profile.OpenAsync()).Store.GetPapersAsync();

    private async Task<Entry> OnlyEntryOnDiskAsync() =>
        Assert.Single(await (await _profile.OpenAsync()).Store.GetAllAsync());

    // A diary with a paper and an entry from its third page.
    private async Task<(IProfileStore Store, Paper Paper, Entry Entry)> CreateWithAPaperAsync(PdfFile? pdf = null)
    {
        var store = await _profile.CreateAsync();
        var paper = TestProfile.APaper(pdf);
        var entry = TestProfile.AnEntry(source: Source.From(paper.Id, page: 3));
        await store.AddPaperAsync(paper);
        await store.AddAsync(entry);
        return (store, paper, entry);
    }

    private void EditPayload(Action<JsonNode> edit)
    {
        var root = JsonNode.Parse(File.ReadAllText(_profile.PayloadPath))!;
        edit(root);
        File.WriteAllText(_profile.PayloadPath, root.ToJsonString());
    }

    private async Task<string?> DamagedPathAsync() =>
        Assert.IsType<OpenOutcome.Damaged>(
            await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock)).Detail.JsonPath;

    [Fact]
    public async Task KeepEveryPartOfAPaperAndItsSource()
    {
        var (_, paper, entry) = await CreateWithAPaperAsync(new PdfFile("a3f2c9d1b07e.pdf", "edge.pdf"));

        var read = Assert.Single(await PapersOnDiskAsync());

        Assert.Equal(paper.Id, read.Id);
        Assert.Equal(paper.Title, read.Title);
        Assert.Equal(paper.BibTeX, read.BibTeX);
        Assert.Equal(paper.Pdf, read.Pdf);
        Assert.Equal(paper.AddedAt, read.AddedAt);
        Assert.Equal(entry.Source, (await OnlyEntryOnDiskAsync()).Source);
    }

    [Fact]
    public async Task SaveAnEditOfAPaper()
    {
        var (store, paper, _) = await CreateWithAPaperAsync();

        paper.Edit("Corrected", bibTeX: null, pdf: null);
        await store.UpdatePaperAsync(paper);

        var read = Assert.Single(await PapersOnDiskAsync());
        Assert.Equal("Corrected", read.Title);
        Assert.Null(read.BibTeX);
    }

    [Fact]
    public async Task DeleteAPaperAndKeepItsNameOnTheEntry()
    {
        var pdf = await _profile.AddPdfAsync();
        var (store, paper, entry) = await CreateWithAPaperAsync(pdf);
        entry.SetSource(entry.Source!.WithoutLink(paper.FullName));

        await store.DeletePaperAsync(paper.Id, [entry]);

        Assert.Empty(await PapersOnDiskAsync());
        Assert.Equal(
            Source.FromDeleted("Author 2024, Edge transport", page: 3), (await OnlyEntryOnDiskAsync()).Source);
        Assert.True(File.Exists(_profile.PaperPath(pdf)));
    }

    [Fact]
    public async Task RefuseToDeleteAPaperAnEntryStillLinksTo()
    {
        var (store, paper, entry) = await CreateWithAPaperAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.DeletePaperAsync(paper.Id, []));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.DeletePaperAsync(paper.Id, [entry]));

        Assert.Single(await PapersOnDiskAsync());
    }

    [Fact]
    public async Task RefuseAPaperItAlreadyHoldsOrDoesNot()
    {
        var (store, paper, _) = await CreateWithAPaperAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddPaperAsync(paper));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => store.UpdatePaperAsync(TestProfile.APaper()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => store.DeletePaperAsync(Guid.NewGuid(), []));

        Assert.Single(await PapersOnDiskAsync());
    }

    // Reading a file from before papers, and one that is damaged

    [Fact]
    public async Task ReadADiaryFromBeforePapers()
    {
        await _profile.CreateWithAsync("Phonons");
        EditPayload(root =>
        {
            root.AsObject().Remove("papers");
            root["entries"]![0]!.AsObject().Remove("source");
        });

        Assert.Empty(await PapersOnDiskAsync());
        Assert.Null((await OnlyEntryOnDiskAsync()).Source);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("title")]
    [InlineData("bibtex")]
    [InlineData("pdf")]
    [InlineData("addedAt")]
    public async Task CallAPaperWithoutOneOfItsKeysDamaged(string key)
    {
        await CreateWithAPaperAsync();
        EditPayload(root => root["papers"]![0]!.AsObject().Remove(key));

        await DamagedPathAsync();
    }

    [Theory]
    [InlineData("null")]
    [InlineData("blank")]
    [InlineData("twice")]
    [InlineData("path")]
    public async Task NameTheImpossiblePaper(string damage)
    {
        await CreateWithAPaperAsync(new PdfFile("a3f2c9d1b07e.pdf", "edge.pdf"));
        EditPayload(root =>
        {
            var papers = root["papers"]!.AsArray();
            var second = papers[0]!.DeepClone();
            if (damage != "twice")
                second["id"] = Guid.NewGuid();
            if (damage == "blank")
                second["title"] = " ";
            if (damage == "path")
                second["pdf"]!["file"] = "../../../secret.pdf";

            papers.Add(damage == "null" ? null : second);
        });

        Assert.Equal("$.papers[1]", await DamagedPathAsync());
    }

    [Theory]
    [InlineData("paperId", null, "$.entries[0]")]
    [InlineData("paperName", "Both", "$.entries[0]")]
    [InlineData("paperId", "3f2a9c1e-5b7d-4e0a-9c1f-2d3e4f5a6b7c", "$.entries[0].source")]
    public async Task NameTheImpossibleSource(string key, string? value, string path)
    {
        await CreateWithAPaperAsync();
        EditPayload(root => root["entries"]![0]!["source"]![key] = value);

        Assert.Equal(path, await DamagedPathAsync());
    }

    [Fact]
    public async Task ReportPapersChangedOutsideIt()
    {
        await CreateWithAPaperAsync();
        EditPayload(root => root["papers"]![0]!["title"] = "Edited by hand");

        Assert.Equal(new OutsideChange.Counts(Gone: 0, Added: 0, Changed: 1), (await _profile.OpenAsync()).Change?.Papers);
    }

    // The PDFs

    [Fact]
    public async Task KeepAPdfUnderANameOfItsOwn()
    {
        var folder = new PaperFolder(_profile.Folder);

        var first = await folder.AddAsync(new MemoryStream(TestProfile.APdf()));
        var second = await folder.AddAsync(new MemoryStream(TestProfile.APdf()));

        Assert.NotEqual(first, second);
        Assert.Equal(TestProfile.APdf(), File.ReadAllBytes(folder.Find(first!)!));
    }

    [Fact]
    public async Task KeepAPdfThatBeginsWithSomethingElse()
    {
        byte[] pdf = [.. "some mail header\n"u8, .. TestProfile.APdf()];

        var name = await new PaperFolder(_profile.Folder).AddAsync(new MemoryStream(pdf));

        Assert.Equal(pdf, File.ReadAllBytes(Path.Combine(_profile.Folder, "papers", name!)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Sign in to read this article</html>")]
    public async Task RefuseWhatIsNotAPdf(string content)
    {
        var folder = new PaperFolder(_profile.Folder);

        Assert.Null(await folder.AddAsync(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content))));
        Assert.False(Directory.Exists(Path.Combine(_profile.Folder, "papers")));
    }

    [Fact]
    public void FindNothingWhereAFileIsMissing()
    {
        var folder = new PaperFolder(_profile.Folder);

        Assert.Null(folder.Find("a3f2c9d1b07e.pdf"));
        Assert.Throws<ArgumentException>(() => folder.Find("../payload.json"));
    }

    // Backups by hand

    [Fact]
    public async Task BringPapersBackWithABackupMadeByHand()
    {
        var pdf = await _profile.AddPdfAsync();
        var (store, _, entry) = await CreateWithAPaperAsync(pdf);
        var file = Path.Combine(_profile.Chosen, "mine.zip");
        await store.BackUpAsync(file);
        Directory.Delete(_profile.Folder, recursive: true);

        await JsonEntryStore.RestoreAsync(_profile.Folder, BackupFile.At(file), _profile.Clock);

        Assert.Equal(TestProfile.APdf(), File.ReadAllBytes(_profile.PaperPath(pdf)));
        Assert.Equal(entry.Source, (await OnlyEntryOnDiskAsync()).Source);
    }

    [Fact]
    public async Task LeavePapersOutOfWhatARestoreReplaces()
    {
        var pdf = await _profile.AddPdfAsync();
        var (store, _, _) = await CreateWithAPaperAsync(pdf);
        var file = Path.Combine(_profile.Chosen, "mine.zip");
        await store.BackUpAsync(file);
        await store.CloseAsync();

        await JsonEntryStore.RestoreAsync(_profile.Folder, BackupFile.At(file), _profile.Clock);

        using var kept = System.IO.Compression.ZipFile.OpenRead(
            Assert.Single(Directory.GetFiles(_profile.PreRestoreFolder)));
        Assert.DoesNotContain(kept.Entries, item => item.FullName.Contains("papers/"));
        Assert.True(File.Exists(_profile.PaperPath(pdf)));
    }

    // Bringing back one entry

    private async Task<LostEntry> LostAsync(IProfileStore store, string backup) =>
        Assert.Single(await store.FindLostEntriesAsync(BackupFile.At(backup)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BringBackAnEntryWithItsPaper(bool isAutomatic)
    {
        var pdf = await _profile.AddPdfAsync();
        var (old, paper, entry) = await CreateWithAPaperAsync(pdf);
        var file = Path.Combine(_profile.Chosen, "mine.zip");
        if (isAutomatic)
        {
            await old.BackUpAutomaticallyAsync(_profile.Chosen);
            file = AutomaticBackups.AllIn(_profile.Chosen)[0].FilePath;
        }
        else
        {
            await old.BackUpAsync(file);
        }

        Directory.Delete(_profile.Folder, recursive: true);
        var store = await _profile.CreateAsync();
        var lost = await LostAsync(store, file);
        await store.BringBackAsync(lost);

        Assert.Equal(paper.Id, lost.Paper?.Id);
        Assert.Equal(paper.Id, Assert.Single(await PapersOnDiskAsync()).Id);
        Assert.Equal(entry.Source, (await OnlyEntryOnDiskAsync()).Source);
        Assert.Equal(TestProfile.APdf(), File.ReadAllBytes(_profile.PaperPath(pdf)));
    }

    [Fact]
    public async Task BringBackAnEntryToAPaperThatIsStillThere()
    {
        var (store, paper, entry) = await CreateWithAPaperAsync();
        var file = Path.Combine(_profile.Chosen, "mine.zip");
        await store.BackUpAsync(file);
        await store.DeleteAsync(entry.Id);
        paper.Edit("Corrected since", paper.BibTeX, pdf: null);
        await store.UpdatePaperAsync(paper);

        await store.BringBackAsync(await LostAsync(store, file));

        Assert.Equal("Corrected since", Assert.Single(await PapersOnDiskAsync()).Title);
    }
}
