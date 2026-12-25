// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.Tests.ViewModels;

public class PaperSheetViewModelShould : PaperTests
{
    private readonly InMemoryEntryStore _store = new([]);
    private readonly List<Paper> _saved = [];
    private int _closed;

    private PaperSheetViewModel ASheet(Paper? paper = null) => new(
        paper, _store, Files, TimeProvider.System, _saved.Add, closed: () => _closed++);

    [Fact]
    public void TakeTheTitleFromTheBibTeX()
    {
        var sheet = ASheet();
        Assert.False(sheet.CanSave);

        sheet.BibTeX = Edge;

        Assert.Equal("Edge transport in thin films", sheet.Title);
        Assert.Equal("Anna Author, Bo Berg, Cy Ceder · Journal of Films · 2024", sheet.About);
        Assert.True(sheet.CanSave);
    }

    [Fact]
    public void LeaveATitleTheUserWroteAlone()
    {
        var sheet = ASheet();
        sheet.Title = "My own name for it";

        sheet.BibTeX = Edge;

        Assert.Equal("My own name for it", sheet.Title);
    }

    [Fact]
    public void FollowTheBibTeXAsItIsCorrected()
    {
        var sheet = ASheet();
        sheet.BibTeX = Edge;

        sheet.BibTeX = Edge.Replace("thin films", "thick films");
        Assert.Equal("Edge transport in thick films", sheet.Title);

        sheet.BibTeX = "";
        Assert.Equal("", sheet.Title);
    }

    [Fact]
    public async Task KeepBibTeXItCannotRead()
    {
        var sheet = ASheet();
        sheet.BibTeX = "not BibTeX";
        Assert.True(sheet.IsBibTeXUnreadable);
        sheet.Title = "By hand";

        await sheet.SaveAsync();

        Assert.Equal("not BibTeX", Assert.Single(_saved).BibTeX);
    }

    [Fact]
    public async Task AddAPaperByItsTitleAlone()
    {
        var sheet = ASheet();
        sheet.Title = "  A talk  ";

        await sheet.SaveAsync();

        var paper = Assert.Single(_saved);
        Assert.Equal(("A talk", null, null), (paper.Title, paper.BibTeX, paper.Pdf));
        Assert.Equal(1, _closed);
    }

    [Fact]
    public async Task KeepNothingWhenCancelled()
    {
        var sheet = ASheet();
        Files.Pdf = APdf();
        await sheet.ChoosePdfAsync();
        sheet.Title = "Edge";

        sheet.Cancel();

        Assert.Empty(_store.PaperFiles.Kept);
        Assert.Empty(_store.Calls);
        Assert.Equal(1, _closed);
    }

    [Fact]
    public async Task SayWhetherCancellingWouldLoseSomething()
    {
        var sheet = ASheet();
        Assert.False(sheet.CancelLosesWords);

        Files.Pdf = APdf();
        await sheet.ChoosePdfAsync();
        Assert.True(sheet.CancelLosesWords);

        sheet.RemovePdf();
        Assert.False(sheet.CancelLosesWords);

        sheet.Title = "Edge";
        Assert.True(sheet.CancelLosesWords);
    }

    [Fact]
    public void LoseNothingWhenAPaperIsLeftAsItWas()
    {
        var sheet = ASheet(Paper.Create("Edge", Edge, new PdfFile("000000000001.pdf", "edge.pdf"), TimeProvider.System.GetLocalNow()));
        Assert.False(sheet.CancelLosesWords);

        sheet.RemovePdf();

        Assert.True(sheet.CancelLosesWords);
    }

    [Fact]
    public async Task AddNothingWhenCancelledWhileThePdfIsCopied()
    {
        var copying = new TaskCompletionSource();
        _store.PaperFiles.Delay = copying.Task;
        var sheet = ASheet();
        Files.Pdf = APdf();
        await sheet.ChoosePdfAsync();
        sheet.Title = "Edge";

        var save = sheet.SaveAsync();
        Assert.False(sheet.CanSave);
        sheet.Cancel();
        copying.SetResult();
        await save;

        Assert.Empty(_store.Calls);
        Assert.Empty(_saved);
        Assert.Equal(1, _closed);
    }

    [Fact]
    public async Task StayOpenForAFileThatIsNoPdf()
    {
        var sheet = ASheet();
        Files.Pdf = APdf("notes.pdf", "Hello");
        await sheet.ChoosePdfAsync();
        sheet.Title = "Edge";

        await sheet.SaveAsync();

        Assert.Equal("notes.pdf is not a PDF.", sheet.Problem);
        Assert.Equal(0, _closed);
        Assert.Empty(_store.Calls);

        sheet.RemovePdf();
        Assert.Null(sheet.Problem);
        await sheet.SaveAsync();
        Assert.Null(Assert.Single(_saved).Pdf);
    }

    [Fact]
    public async Task SayWhyAPdfCouldNotBeRead()
    {
        var sheet = ASheet();
        Files.Pdf = new PickedPdf("edge.pdf", () => throw new IOException("The stick is gone."));
        await sheet.ChoosePdfAsync();
        sheet.Title = "Edge";

        await sheet.SaveAsync();

        Assert.Equal("edge.pdf couldn't be added. The stick is gone.", sheet.Problem);
        Assert.True(sheet.CanSave);
    }

    [Fact]
    public async Task ChangeAPaperAndKeepItsPdf()
    {
        var pdf = new PdfFile("one.pdf", "edge.pdf");
        var paper = APaper("Edge", Edge, pdf);
        await _store.AddPaperAsync(paper);
        var sheet = ASheet(paper);
        Assert.Equal(("Edit paper", "Save", "edge.pdf"), (sheet.Heading, sheet.SaveText, sheet.PdfLabel));

        sheet.Title = "Edges";
        await sheet.SaveAsync();

        Assert.Equal(("Edges", pdf), (paper.Title, paper.Pdf));
        Assert.Same(paper, Assert.Single(_saved));
    }
}
