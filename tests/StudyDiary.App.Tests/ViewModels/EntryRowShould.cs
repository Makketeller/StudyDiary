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
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class EntryRowShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Q", "First line\nSecond line", "Q", "First line")]
    [InlineData("Q", "\n\n  First line", "Q", "First line")]
    [InlineData("Q", "", "Q", "")]
    [InlineData("", "First line\n\nSecond line", "First line", "Second line")]
    [InlineData("  ", "\nOnly line\n", "Only line", "")]
    [InlineData("Q", "## A **bold** start", "Q", "A bold start")]
    [InlineData("", "- one\n- two", "one", "two")]
    [InlineData("", "---", "---", "")]
    [InlineData("What does `f(x)` *mean*?\nIn words.", "A", "What does f(x) mean?\nIn words.", "A")]
    [InlineData("---", "A", "---", "A")]
    public async Task ShowTheTitleAndThenTheFirstWords(
        string title, string body, string headline, string preview)
    {
        var row = await ARow(title, body);

        Assert.Equal(headline, TextOf(row.Headline));
        Assert.Equal(preview, TextOf(row.Preview));
    }

    [Fact]
    public async Task KeepItsFormulasForTheListToDraw()
    {
        var row = await ARow("What is $E$?", "$$mc^2$$");

        Assert.Equal([new("What is "), new("$E$", Latex: "E"), new("?")], row.Headline);
        Assert.Equal([new("$$mc^2$$", Latex: "mc^2")], row.Preview);
    }

    [Theory]
    [InlineData("Q", "A", true, true)]
    [InlineData("Q", " ", true, false)]
    [InlineData(" ", "A", false, true)]
    public async Task LeaveNoGapForAMissingTitleOrBody(
        string title, string body, bool hasTitle, bool hasBody)
    {
        var row = await ARow(title, body);

        Assert.Equal(hasTitle, row.HasTitle);
        Assert.Equal(hasBody, row.HasBody);
    }

    [Fact]
    public async Task NameTheDayInFull() =>
        Assert.Equal("Tuesday 22 December 2026", (await ARow("Q", "A")).Day);

    private static string TextOf(IEnumerable<TextPiece> pieces) => string.Concat(pieces.Select(piece => piece.Text));

    // Made the way the app makes one: by the diary.
    private static async Task<EntryRow> ARow(string title, string body)
    {
        var entry = Entry.Create(title, body, DateOnly.FromDateTime(Now.DateTime), Now);
        var diary = await DiaryViewModel.LoadAsync(
            new InMemoryEntryStore([entry]), new ManualTimeProvider(Now), new LeitnerScheduler(),
            LeitnerLadder.Default, new Random(1), new FakeDiaryKeeper(), new FakeFilePicker(),
            new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());

        return Assert.Single(diary.Rows);
    }
}
