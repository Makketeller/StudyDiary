// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>A diary with papers, for every test about them.</summary>
public abstract class PaperTests
{
    protected const string Edge = """
        @article{author2024,
          title = {Edge transport in thin films},
          author = {Author, Anna and Berg, Bo and Ceder, Cy},
          journal = {Journal of Films},
          year = 2024
        }
        """;

    protected static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.FromHours(1));

    // xunit keeps what is set here for the test.
    protected PaperTests() => SynchronizationContext.SetSynchronizationContext(new OneAtATime());

    private protected FakeFilePicker Files { get; } = new();

    private protected FakePaperOpener Opener { get; } = new();

    private protected FakeDiaryKeeper Keeper { get; } = new();

    private protected FakeShownDays ShownDays { get; } = new();

    private protected FakeGuideKeeper Guides { get; } = new();

    protected static Paper APaper(string title, string? bibTeX = null, PdfFile? pdf = null, int daysAgo = 0) =>
        Paper.Create(title, bibTeX, pdf, Now.AddDays(-daysAgo));

    protected static Entry AnEntry(string title, Source? source = null, string body = "Body", int daysAgo = 0)
    {
        var at = Now.AddDays(-daysAgo);
        var entry = Entry.Create(title, body, DateOnly.FromDateTime(at.DateTime), at);
        entry.SetSource(source);
        return entry;
    }

    protected static Source From(Paper paper, int? page = null, bool isAnswer = false) =>
        Source.From(paper.Id, page, isAnswer);

    private protected Task<DiaryViewModel> ADiary(IEnumerable<Entry> entries, params Paper[] papers) =>
        ADiary(new InMemoryEntryStore(entries, papers: papers));

    private protected async Task<DiaryViewModel> ADiary(InMemoryEntryStore store)
    {
        // From here on the test itself takes turns with what it started.
        await Task.Yield();
        return await DiaryViewModel.LoadAsync(
            store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default,
            new Random(1), Keeper, Files, new FakeThemeKeeper(), Opener, ShownDays, new FakeQuickCapture(), new FakeSessionSize(), Guides);
    }

    protected static PickedPdf APdf(string label = "edge.pdf", string content = "%PDF-1.7") =>
        new(label, () => Task.FromResult<Stream>(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content))));

    protected static string TextOf(IEnumerable<TextPiece> pieces) => string.Concat(pieces.Select(piece => piece.Text));
}
