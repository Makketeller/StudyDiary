// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>The search over everything, from the button to what a click opens.</summary>
public class DiaryViewModelSearchShould : PaperTests
{
    private const string Pdf = "one.pdf";

    private readonly Paper _paper = APaper("Films", Edge, new PdfFile(Pdf, "films.pdf"));

    // Finding

    [Fact]
    public async Task FindAWordInAnEntryALogPostAndAPaper()
    {
        var (diary, _) = await ADiaryWithEverything();
        await SearchFor(diary, "edge");

        Assert.Equal(["Entries", "Papers", "Daily log"], diary.Search.Sections.Select(section => section.Heading));
        Assert.Equal("Why is it zero? | 22 December 2026 | Current runs along the [edge].", Rows(diary, 0).Single());
        Assert.Equal(
            ["Films | p. 2 | Transport along the [edge].", "Films | p. 4 | The [edge] again."], Rows(diary, 1));
        Assert.Equal("Monday 21 December 2026 | 12:00 | The [edge] picture holds.", Rows(diary, 2).Single());
        Assert.Null(diary.Search.EmptyText);
        Assert.False(diary.Search.ShowsHints);
    }

    [Fact]
    public async Task ShowOneKindAlone()
    {
        var (diary, _) = await ADiaryWithEverything();
        await SearchFor(diary, "edge");

        Kind(diary, SearchKind.DailyLog).Choose();
        Assert.Equal("Daily log", Assert.Single(diary.Search.Sections).Heading);
        Assert.Equal([SearchKind.DailyLog], diary.Search.Kinds.Where(kind => kind.IsChosen).Select(kind => kind.Kind));

        await SearchFor(diary, "zero");
        Assert.Empty(diary.Search.Sections);
        Assert.Contains("under Everything", diary.Search.EmptyText);
        Assert.False(diary.Search.ShowsHints);

        Kind(diary, SearchKind.Everything).Choose();
        Assert.Equal("Entries", Assert.Single(diary.Search.Sections).Heading);
    }

    [Fact]
    public async Task SayWhenThereIsNothing()
    {
        var (diary, _) = await ADiaryWithEverything();
        diary.OpenSearch();
        Assert.Contains("Finds words", diary.Search.EmptyText);

        Assert.True(diary.Search.ShowsHints);

        await SearchFor(diary, "zebra");
        Assert.Equal("Nothing found.", diary.Search.EmptyText);
        Assert.True(diary.Search.ShowsHints);

        await SearchFor(diary, "");
        Assert.Contains("Finds words", diary.Search.EmptyText);
    }

    [Fact]
    public async Task PutTheWordItselfBeforeOneLikeIt()
    {
        var diary = await ADiary(
        [
            AnEntry("Slip", body: "The tranport"), AnEntry("Within", body: "Magnetotransport", daysAgo: 1),
            AnEntry("Old", body: "transport", daysAgo: 9), AnEntry("New", body: "transport", daysAgo: 2),
        ]);

        await SearchFor(diary, "transport");

        Assert.Equal(["New", "Old", "Within", "Slip"], Rows(diary, 0).Select(row => row.Split(" | ")[0]));
    }

    [Fact]
    public async Task FindAWordWithASlipBeforeItIsFinished()
    {
        var diary = await ADiary([AnEntry("Long", body: "A topological insulator"), AnEntry("Short", body: "The topology")]);

        await SearchFor(diary, "topolgic");
        Assert.StartsWith("Long", Rows(diary, 0).Single());

        // "topology" is almost "topolgy", so what only begins like it is left out.
        await SearchFor(diary, "topolgy");
        Assert.StartsWith("Short", Rows(diary, 0).Single());
    }

    [Fact]
    public async Task FindAPaperByAWordBegunWithASlip()
    {
        var (diary, _) = await ADiaryWithEverything();

        await SearchFor(diary, "trasnpo");

        Assert.Contains(Rows(diary, 0), row => row.StartsWith("Films | p. 2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FindAnEntryByItsTag()
    {
        var entry = AnEntry("Tagged");
        entry.SetTags([new Tag("physics")]);
        var diary = await ADiary([entry, AnEntry("Not")]);

        await SearchFor(diary, "#phys");

        Assert.StartsWith("Tagged", Rows(diary, 0).Single());
    }

    [Fact]
    public async Task FindAPaperByItsAuthorAndAWordInside()
    {
        var (diary, _) = await ADiaryWithEverything();

        await SearchFor(diary, "berg");
        Assert.Equal(
            "Films |  | Anna Author, Bo [Berg], Cy Ceder · Journal of Films · 2024", Rows(diary, 0).Single());

        await SearchFor(diary, "berg again");
        Assert.Equal("Films | p. 4 | The edge [again].", Rows(diary, 0).Single());
    }

    [Fact]
    public async Task ShowMoreWhenAsked()
    {
        var (diary, _) = await ADiaryWithEverything(
            Enumerable.Range(0, 60).Select(i => AnEntry($"Edge {i}", daysAgo: i)));
        foreach (var page in Enumerable.Range(1, 5))
            Opener.Document.Texts[page] = new PageWriter().Line($"The edge on {page}.", 50, 50).Read();
        await SearchFor(diary, "edge");
        Assert.Equal((6, "55 more"), (Rows(diary, 0).Length, diary.Search.Sections[0].MoreText));
        Assert.Equal(3, Rows(diary, 1).Length);
        Assert.Equal("2 more pages in this paper", diary.Search.Sections[1].Rows[2].MoreText);

        diary.Search.Sections[0].ShowMore();
        diary.Search.Sections[1].Rows[2].ShowMore();

        Assert.Equal((46, "15 more"), (Rows(diary, 0).Length, diary.Search.Sections[0].MoreText));
        Assert.Equal(5, Rows(diary, 1).Length);
        Assert.All(diary.Search.Sections[1].Rows, row => Assert.Null(row.MoreText));
    }

    // Opening

    [Fact]
    public async Task OpenAnEntryTheFilterHides()
    {
        var (diary, _) = await ADiaryWithEverything([AnEntry("Other")]);
        diary.Filter.Words = "other";
        await SearchFor(diary, "zero");

        await diary.Search.Sections[0].Rows[0].OpenAsync();

        Assert.True(diary.ShowsEntries);
        Assert.Equal("Why is it zero?", diary.SelectedEntry?.Title);

        diary.OpenSearch();
        Assert.Equal("zero", diary.Search.Words);
        Assert.Single(diary.Search.Sections);
    }

    [Fact]
    public async Task OpenTheDayOfALogPost()
    {
        var (diary, _) = await ADiaryWithEverything();
        await SearchFor(diary, "picture");

        await diary.Search.Sections[0].Rows[0].OpenAsync();

        Assert.True(diary.ShowsDailyLog);
        Assert.Equal("Monday 21 December 2026", diary.DailyLog.Heading);
    }

    [Fact]
    public async Task OpenAPaperAtThePageWithTheWordLitUp()
    {
        var (diary, _) = await ADiaryWithEverything();
        await SearchFor(diary, "trasnport edge");

        await diary.Search.Sections[0].Rows[0].OpenAsync();

        Assert.Equal(2, diary.Reader?.Page);
        Assert.Equal("Search", diary.Reader?.BackText);
        Assert.Equal("Transport", diary.Reader?.Words);
        Assert.True(diary.Reader?.IsFinding);
        Assert.Equal(2, diary.Reader?.Current?.Page);

        await diary.Reader!.CloseAsync();

        Assert.True(diary.ShowsSearch);
        Assert.Equal("trasnport edge", diary.Search.Words);
    }

    [Fact]
    public async Task OpenThePageOfAPaperFoundByItsDetails()
    {
        var (diary, _) = await ADiaryWithEverything();
        await SearchFor(diary, "ceder");

        await diary.Search.Sections[0].Rows[0].OpenAsync();

        Assert.True(diary.ShowsPapers);
        Assert.Same(_paper, diary.Papers.SelectedRow?.Paper);
    }

    [Fact]
    public async Task SayWhyAPaperDoesNotOpen()
    {
        var (diary, store) = await ADiaryWithEverything();
        await SearchFor(diary, "transport");
        store.PaperFiles.Kept.Clear();

        await diary.Search.Sections[0].Rows[0].OpenAsync();

        Assert.True(diary.ShowsPapers);
        Assert.Contains("films.pdf is missing", diary.Papers.Problem);
    }

    [Fact]
    public async Task FindWhatWasWrittenBesideAPaperOnceItCloses()
    {
        var (diary, _) = await ADiaryWithEverything();
        await SearchFor(diary, "transport");
        await diary.Search.Sections[0].Rows[0].OpenAsync();
        diary.Entries.Insert(0, AnEntry("Transport too"));

        await diary.Reader!.CloseAsync();
        await diary.Search.SearchAsync();

        Assert.Equal(["Entries", "Papers"], diary.Search.Sections.Select(section => section.Heading));
    }

    // The search stays open behind a review and "Your data", and is not opened
    // again after them.
    [Fact]
    public async Task FindAnEntryTaggedInAReviewMeanwhile()
    {
        var diary = await ADiary([AnEntry("Lenses", daysAgo: 1)]);
        await SearchFor(diary, "#optics");
        diary.StartReview();
        diary.Session!.StartTagging();
        diary.Session.Tagging!.Tags = "optics";
        await diary.Session.Tagging.SaveAsync();

        await diary.Search.SearchAsync();

        Assert.StartsWith("Lenses", Rows(diary, 0).Single());
    }

    [Fact]
    public async Task FindAnEntryThatCameBackMeanwhile()
    {
        Keeper.Copies.Add(new KeptCopy(BackupFile.At("/2026-10-02_10-00-00+0000.zip"), "Backup"));
        Keeper.LostEntries.Add(new LostEntryOffer(AnEntry("Lenses"), Paper: null, () => Task.CompletedTask));
        var diary = await ADiary([AnEntry("Films")]);
        await SearchFor(diary, "lenses");
        await diary.OpenYourDataAsync();
        var yourData = diary.YourData!;
        yourData.Copies.Selected = yourData.Copies.Rows[0];
        await yourData.FindLostEntriesAsync();
        yourData.SelectedLostEntry = yourData.LostEntries[0];
        await yourData.BringBackAsync();

        await diary.Search.SearchAsync();

        Assert.StartsWith("[Lenses]", Rows(diary, 0).Single());
    }

    [Fact]
    public async Task FindAThoughtCapturedMeanwhileAndStayOpen()
    {
        var diary = await ADiary([AnEntry("Films")]);
        await SearchFor(diary, "lenses");
        diary.Show([AnEntry("Lenses")]);

        await diary.Search.SearchAsync();

        Assert.True(diary.ShowsSearch);
        Assert.StartsWith("[Lenses]", Rows(diary, 0).Single());
    }

    // The text inside papers

    [Fact]
    public async Task ReadAPaperOnlyOnce()
    {
        var (diary, store) = await ADiaryWithEverything();
        await SearchFor(diary, "transport");
        Assert.Equal(5, store.PaperTexts.Kept[Pdf].Count);
        Assert.True(Opener.Document.IsDisposed);
        Assert.Null(diary.Search.ProgressText);

        Opener.Refusal = "Not again.";
        var later = await ADiary(store);
        await SearchFor(later, "transport");

        Assert.Single(later.Search.Sections);
        Assert.Null(later.Search.UnreadText);
    }

    [Fact]
    public async Task SearchAPaperWhoseTextCannotBeKept()
    {
        var (diary, store) = await ADiaryWithEverything();
        store.PaperTexts.IsFull = true;

        await SearchFor(diary, "transport");

        Assert.Single(diary.Search.Sections);
    }

    [Fact]
    public async Task ReadAPaperAsSoonAsItIsAdded()
    {
        var store = new InMemoryEntryStore([]);
        Opener.Document.Texts[1] = new PageWriter().Line("Transport.", 50, 50).Read();
        var diary = await ADiary(store);
        diary.OpenPapers();
        Files.Pdf = APdf();
        diary.Papers.Add();
        await diary.PaperSheet!.ChoosePdfAsync();
        diary.PaperSheet.Title = "New";

        await diary.PaperSheet.SaveAsync();
        await WaitFor(() => store.PaperTexts.Kept.Count == 1);

        Assert.StartsWith("Transport", Assert.Single(store.PaperTexts.Kept).Value[0]);
    }

    [Fact]
    public async Task ForgetTheTextOfADeletedPaper()
    {
        var (diary, store) = await ADiaryWithEverything();
        await SearchFor(diary, "transport");
        diary.Papers.AskToDelete();

        await diary.Papers.DeleteAsync();

        Assert.Empty(store.PaperTexts.Kept);
        await SearchFor(diary, "transport");
        Assert.Empty(diary.Search.Sections);
    }

    [Fact]
    public async Task DrawTheFormulasInWhatWasFound()
    {
        var titled = AnEntry("What is $E$?", body: "The energy.");
        var untitled = AnEntry("", body: "Here $p$ counts.\n\nSo does the energy.");
        var diary = await ADiary(new InMemoryEntryStore([titled, untitled]));

        await SearchFor(diary, "energy");

        Assert.Equal(
            ["E", "p"],
            diary.Search.Sections.Single().Rows.SelectMany(row => row.Title).Select(piece => piece.Latex).OfType<string>().Order());
    }

    [Fact]
    public async Task NameThePapersItCannotSearchInside()
    {
        var scan = APaper("A scan", pdf: new PdfFile("scan.pdf", "scan.pdf"));
        var gone = APaper("Gone", pdf: new PdfFile("gone.pdf", "gone.pdf"));
        var store = new InMemoryEntryStore([], papers: [scan, gone, APaper("Without")]);
        store.PaperFiles.Kept.Add("scan.pdf");
        var diary = await ADiary(store);

        await SearchFor(diary, "scan");

        Assert.Equal(
            "Not searched inside: A scan (its pages are pictures), Gone (its PDF is missing).", diary.Search.UnreadText);
        Assert.StartsWith("A [scan] | ", Rows(diary, 0).Single());
    }

    [Fact]
    public async Task NameAPaperThatIsLocked()
    {
        var (diary, _) = await ADiaryWithEverything();
        Opener.Password = "secret";

        await SearchFor(diary, "transport");

        Assert.Contains("its PDF is locked with a password", diary.Search.UnreadText);
    }

    [Fact]
    public async Task TryAgainAPaperThatCameBack()
    {
        var (diary, store) = await ADiaryWithEverything();
        store.PaperFiles.Kept.Clear();
        await SearchFor(diary, "transport");
        Assert.Contains("its PDF is missing", diary.Search.UnreadText);

        store.PaperFiles.Kept.Add(Pdf);
        await SearchFor(diary, "transport");

        Assert.Null(diary.Search.UnreadText);
        Assert.Single(diary.Search.Sections);
    }

    [Fact]
    public async Task SayHowFarItIsAndSearchTheRestMeanwhile()
    {
        var (diary, _) = await ADiaryWithEverything();
        var slow = new TaskCompletionSource();
        Opener.Delay = slow.Task;
        diary.OpenSearch();
        diary.Search.Words = "edge";
        await WaitFor(() => diary.Search.ProgressText is not null);

        Assert.Contains("1 of 1", diary.Search.ProgressText);
        await diary.Search.SearchAsync();
        Assert.Equal(["Entries", "Daily log"], diary.Search.Sections.Select(section => section.Heading));

        slow.SetResult();
        await WaitFor(() => diary.Search.ProgressText is null && diary.Search.Sections.Length == 3);
    }

    // An entry, a post and a paper, all about an edge.
    private async Task<(DiaryViewModel Diary, InMemoryEntryStore Store)> ADiaryWithEverything(
        IEnumerable<Entry>? more = null)
    {
        Opener.Document.Texts[2] = new PageWriter().Line("Transport along the edge.", 50, 50).Read();
        Opener.Document.Texts[4] = new PageWriter().Line("The edge again.", 50, 50).Read();
        var yesterday = Now.AddDays(-1);
        var store = new InMemoryEntryStore(
            [AnEntry("Why is it zero?", body: "It is odd. Current runs along the **edge**."), .. more ?? []],
            [DayLog.Create("The edge picture holds.", DateOnly.FromDateTime(yesterday.DateTime), yesterday)],
            [_paper]);
        store.PaperFiles.Kept.Add(Pdf);
        return (await ADiary(store), store);
    }

    private static async Task SearchFor(DiaryViewModel diary, string words)
    {
        diary.OpenSearch();
        diary.Search.Words = words;
        await diary.Search.OpenAsync();
        await diary.Search.SearchAsync();
    }

    private static SearchKindChoice Kind(DiaryViewModel diary, SearchKind kind) =>
        diary.Search.Kinds.Single(choice => choice.Kind == kind);

    private static string[] Rows(DiaryViewModel diary, int section) =>
        [.. diary.Search.Sections[section].Rows.Select(row => $"{Text(row.Title)} | {row.Where} | {Text(row.Snippet)}")];

    private static string Text(IEnumerable<SnippetPiece> pieces) =>
        string.Concat(pieces.Select(piece => piece.IsFound ? $"[{piece.Text}]" : piece.Text));

    private static async Task WaitFor(Func<bool> isSo)
    {
        for (var i = 0; !isSo() && i < 500; i++)
            await Task.Delay(10);
        Assert.True(isSo());
    }
}
