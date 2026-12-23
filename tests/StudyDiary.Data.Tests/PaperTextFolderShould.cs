// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public sealed class PaperTextFolderShould : IDisposable
{
    private const string Name = "a3f2c9d1b07e.pdf";

    private readonly string _root = Directory.CreateTempSubdirectory().FullName;
    private readonly string _profile;
    private readonly PaperTextFolder _texts;

    public PaperTextFolderShould()
    {
        _profile = DataLayout.DefaultProfileFolder(_root);
        Directory.CreateDirectory(Path.Combine(_profile, "papers"));
        File.WriteAllText(Pdf(Name), "%PDF-1");
        _texts = new PaperTextFolder(_profile);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task GiveBackWhatItKeeps()
    {
        Assert.Null(await _texts.ReadAsync(Name));

        await _texts.KeepAsync(Name, ["First – page", "", "Third"]);

        Assert.Equal(["First – page", "", "Third"], await _texts.ReadAsync(Name));
    }

    // In no backup, which holds the profile's folder.
    [Fact]
    public async Task KeepItOutsideTheProfile()
    {
        await _texts.KeepAsync(Name, ["Page"]);

        Assert.True(File.Exists(TextOf(Name)));
        Assert.Equal([Path.Combine(_profile, "papers")], Directory.GetFileSystemEntries(_profile));
    }

    [Fact]
    public async Task GiveNothingOnceThePdfChanged()
    {
        await _texts.KeepAsync(Name, ["Page"]);

        File.AppendAllText(Pdf(Name), "more");
        Assert.Null(await _texts.ReadAsync(Name));

        File.Delete(Pdf(Name));
        Assert.Null(await _texts.ReadAsync(Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"version\": 1")]
    [InlineData("{ \"version\": 1, \"pdfBytes\": 6 }")]
    [InlineData("{ \"version\": 0, \"pdfBytes\": 6, \"pages\": [\"Old\"] }")]
    [InlineData("{ \"version\": 1, \"pdfBytes\": 6, \"pages\": [null] }")]
    public async Task GiveNothingWhenItsFileIsNoGood(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(TextOf(Name))!);
        File.WriteAllText(TextOf(Name), content);

        Assert.Null(await _texts.ReadAsync(Name));
    }

    [Fact]
    public async Task DeleteOnlyTheTextOfOtherPapers()
    {
        const string Other = "000000000000.pdf";
        File.WriteAllText(Pdf(Other), "%PDF-2");
        await _texts.KeepAsync(Name, ["Page"]);
        await _texts.KeepAsync(Other, ["Page"]);
        var notOurs = Path.Combine(Path.GetDirectoryName(TextOf(Name))!, "notes.json");
        File.WriteAllText(notOurs, "{}");

        _texts.KeepOnly(new HashSet<string> { Name });

        Assert.True(File.Exists(TextOf(Name)));
        Assert.False(File.Exists(TextOf(Other)));
        Assert.True(File.Exists(notOurs));
        Assert.True(File.Exists(Pdf(Other)));
    }

    [Fact]
    public void HaveNothingToDeleteBeforeTheFirst() => _texts.KeepOnly(new HashSet<string>());

    [Fact]
    public async Task RefuseANameThatIsNoPapers() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _texts.KeepAsync("../payload.json", []));

    private string Pdf(string name) => Path.Combine(_profile, "papers", name);

    private string TextOf(string name) => Path.Combine(_root, "studydiary", "paper-text", "default", name + ".json");
}
