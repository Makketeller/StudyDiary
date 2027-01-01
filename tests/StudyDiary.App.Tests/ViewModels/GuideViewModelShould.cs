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

public class GuideViewModelShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 12, 0, 0, TimeSpan.FromHours(1));
    private static readonly DateOnly Today = new(2026, 12, 25);

    private readonly FakeGuideKeeper _keeper = new();

    // The first start

    [Fact]
    public async Task WelcomeWhoeverOpensAnEmptyDiaryForTheFirstTime()
    {
        _keeper.WasWelcomed = false;

        var diary = await ADiary();

        Assert.True(diary.ShowsWelcome);
        Assert.True(diary.IsAtTheDiary);
        Assert.False(diary.ShowsEntries);
        // The page has it in large.
        Assert.Null(diary.MenuPuff);
        // Only looking at it is no answer.
        Assert.False(_keeper.WasWelcomed);
    }

    [Fact]
    public async Task NotWelcomeSomeoneWhoHasWrittenSomething()
    {
        _keeper.WasWelcomed = false;

        Assert.True((await ADiary(AnEntry("Q"))).ShowsEntries);
        Assert.True((await ADiary(new InMemoryEntryStore([], [APost()]))).ShowsEntries);
        Assert.True((await ADiary(new InMemoryEntryStore([], papers: [Paper.Create("A paper", null, null, Now)])))
            .ShowsEntries);
    }

    [Fact]
    public async Task WelcomeOnlyUntilItIsAnsweredWhicheverWay()
    {
        _keeper.WasWelcomed = false;
        var diary = await ADiary();

        diary.OpenPapers();

        Assert.True(_keeper.WasWelcomed);
        Assert.True((await ADiary()).ShowsEntries);
    }

    // The quick start

    [Fact]
    public async Task LeadThroughTheQuickStart()
    {
        _keeper.WasWelcomed = false;
        var diary = await ADiary();
        var guide = diary.Guide;

        guide.StartQuickStart();
        Assert.Equal("Quick start, step 1 of 4", guide.Heading);
        Assert.Equal("Skip", guide.StopText);
        Assert.True(guide.Holds);
        var writing = diary.Writing!;
        Assert.Null(guide.Line!.Target);

        writing.Title = "What is a phonon?";
        writing.Body = "A quantum of lattice vibration.";
        Assert.Equal(GuideTarget.Save, guide.Line.Target);

        await writing.SaveAsync();
        Assert.Equal("Quick start, step 2 of 4", guide.Heading);
        Assert.Equal(GuideTarget.FreePractice, guide.Line.Target);
        Assert.True(guide.HasPuff);
        Assert.True(diary.ShowsEntries);

        var before = diary.Entries[0].ReviewState;

        // Straight to the entry, with no question about how.
        diary.AskHowToPractise();
        Assert.Null(diary.PracticeStart);
        var practice = Assert.IsType<PracticeViewModel>(diary.Session);
        Assert.Equal("What is a phonon?", practice.CurrentEntry!.Title);
        Assert.Equal("Quick start, step 3 of 4", guide.Heading);
        Assert.Equal(GuideTarget.Reveal, guide.Line.Target);
        Assert.True(guide.HasPuff);

        practice.Reveal();
        Assert.Equal(GuideTarget.Answer, guide.Line.Target);

        await practice.AnswerAsync(ReviewOutcome.Fail);
        Assert.StartsWith("That is how a review works.", guide.Line.Text);
        // The page has a large one there.
        Assert.False(guide.HasPuff);
        Assert.Equal("Next", guide.Line.Button);

        guide.Next();
        Assert.Null(diary.Session);
        Assert.Equal("Quick start, step 4 of 4", guide.Heading);
        Assert.Equal(GuideTarget.DailyLog, guide.Line.Target);

        diary.OpenDailyLog();
        Assert.Equal("Done", guide.Line.Button);
        Assert.True(guide.HasPuff);

        guide.Next();
        Assert.False(guide.IsShown);
        Assert.True(diary.ShowsEndOfQuickStart);
        Assert.Null(diary.MenuPuff);
        // Practice left it where it was: it comes back tomorrow.
        var entry = Assert.Single(diary.Entries);
        Assert.Equal(before, entry.ReviewState);
    }

    [Fact]
    public async Task PractiseOnlyTheNewEntryInTheQuickStart()
    {
        var diary = await ADiary(AnEntry("Old", daysAgo: 3));
        await WriteInQuickStart(diary, "New");

        diary.AskHowToPractise();
        Assert.Equal("New", diary.Session!.CurrentEntry!.Title);
        diary.Session.Reveal();
        await diary.Session.AnswerAsync(ReviewOutcome.Pass);

        Assert.True(diary.Session.IsSessionOver);
        diary.Guide.Stop();
        diary.Session.Finish();
        diary.AskHowToPractise();
        Assert.NotNull(diary.PracticeStart);
    }

    [Fact]
    public async Task FindTheWayBackWhenSomeoneStrays()
    {
        var diary = await ADiary();
        var guide = diary.Guide;

        guide.StartQuickStart();
        diary.Writing!.Cancel();
        Assert.Equal(GuideTarget.NewEntry, guide.Line!.Target);

        diary.OpenDailyLog();
        Assert.Equal(GuideTarget.NewEntry, guide.Line.Target);

        diary.StartNewEntry();
        diary.Writing!.Title = "Q";
        await diary.Writing.SaveAsync();
        diary.AskHowToPractise();
        // Escape in the middle of the question.
        diary.Session!.Finish();
        Assert.Equal(GuideTarget.FreePractice, guide.Line.Target);

        diary.StartReview();
        Assert.Equal("Press Esc to go on.", guide.Line.Text);
    }

    [Fact]
    public async Task AskForAQuestionWhenTheFirstEntryHasNone()
    {
        var diary = await ADiary();
        diary.Guide.StartQuickStart();
        diary.Writing!.Body = "Only a thought";
        await diary.Writing.SaveAsync();
        Assert.Equal(GuideTarget.Edit, diary.Guide.Line!.Target);

        diary.StartEdit();
        diary.Writing!.Title = "And its question";
        await diary.Writing.SaveAsync();

        Assert.Equal("Quick start, step 2 of 4", diary.Guide.Heading);
    }

    [Fact]
    public async Task LeaveTheAppAloneOnceSkipped()
    {
        var diary = await ADiary();
        diary.Guide.StartQuickStart();

        diary.Guide.Stop();

        Assert.False(diary.Guide.IsShown);
        Assert.Null(diary.Guide.Heading);
        Assert.NotNull(diary.Writing);
    }

    // The full guide

    public static TheoryData<string> Chapters => [.. GuideChapter.All.Select(chapter => chapter.Key)];

    // A guide holds back what it does not ask for (DESIGN §10), so whatever it
    // says, there has to be a way on. This does only what it asks, and each line
    // must either have a button or point at something to press.
    [Theory]
    [MemberData(nameof(Chapters))]
    public async Task LeadToTheEndOfAChapterByWhatItAsksFor(string key)
    {
        var tagged = AnEntry("Q", daysAgo: 30);
        tagged.SetTags(TagText.Read("physics"));
        var diary = await ADiary(tagged);
        diary.Guide.Start(Chapter(key));

        for (var done = 0; diary.Guide.IsShown; done++)
        {
            Assert.True(done < 30, diary.Guide.Line!.Text);
            await DoAsAsked(diary);
        }

        Assert.True(diary is { ShowsHelp: true, Help.ShowsFullGuide: true });
        Assert.Contains(key, _keeper.Finished);
        Assert.True(diary.Help.Chapters.Single(row => row.Name == Chapter(key).Name).IsFinished);
    }

    [Fact]
    public async Task GoOnOnceAnArrowChoseAnotherEntry()
    {
        var diary = await ADiary(AnEntry("One", daysAgo: 3), AnEntry("Two", daysAgo: 2));
        diary.Guide.Start(Chapter("keyboard"));
        while (diary.Guide.Line!.Button is null)
            await DoAsAsked(diary);
        var asked = diary.Guide.Line;
        Assert.Contains("Press Down to try it.", asked.Text);

        // What the list does with an arrow.
        diary.SelectedEntry = diary.Entries.First(entry => entry != diary.SelectedEntry);

        Assert.NotEqual(asked, diary.Guide.Line);
        Assert.Contains("Space reveals", diary.Guide.Line.Text);
    }

    private static async Task DoAsAsked(DiaryViewModel diary)
    {
        var line = diary.Guide.Line!;
        if (line.Button is not null)
        {
            diary.Guide.Next();
            return;
        }

        if (diary.Writing is { Graph: { } graph })
        {
            graph.Cancel();
            return;
        }

        if (diary.Writing is { Molecule: { } molecule })
        {
            molecule.Cancel();
            return;
        }

        if (diary.PaperSheet is { } paper)
        {
            paper.Cancel();
            return;
        }

        Assert.True(diary.Guide.Holds, line.Text);
        switch (line.InUse.First())
        {
            case GuideTarget.NewEntry: diary.StartNewEntry(); break;
            case GuideTarget.Bold: diary.Writing!.Body = "**Bold**"; break;
            case GuideTarget.Save: (diary.Writing ?? diary.DailyLog.Writing)!.Cancel(); break;
            case GuideTarget.Symbols: diary.Writing!.Symbols.IsOpen = true; break;
            case GuideTarget.Graph: diary.Writing!.StartGraph(_ => { }); break;
            case GuideTarget.Constants: diary.Writing!.Constants.IsOpen = true; break;
            case GuideTarget.ConstantPanel: diary.Writing!.Body += "$c$"; break;
            case GuideTarget.Molecule: diary.Writing!.StartMolecule(_ => { }); break;
            case GuideTarget.Review: diary.StartReview(); break;
            case GuideTarget.Reveal: diary.Session!.Reveal(); break;
            case GuideTarget.Answer: await diary.Session!.AnswerAsync(ReviewOutcome.Pass); break;
            case GuideTarget.DailyLog: diary.OpenDailyLog(); break;
            case GuideTarget.LogWrite: diary.DailyLog.Write(); break;
            case GuideTarget.LookBack: diary.OpenLookBack(); break;
            case GuideTarget.Papers: diary.OpenPapers(); break;
            case GuideTarget.AddPaper: diary.Papers.Add(); break;
            case GuideTarget.Diary: diary.ShowWholeDiary(); break;
            case GuideTarget.Tags: diary.Filter.Tags[0].ToggleAlone(); break;
            case GuideTarget.FilterMenu: diary.Filter.IsUnfolded = true; break;
            case GuideTarget.Search: diary.OpenSearch(); break;
            case GuideTarget.YourData: diary.OpenYourData(); break;
            case var other: Assert.Fail($"{other}: {line.Text}"); break;
        }

        Assert.NotEqual(line, diary.Guide.Line);
    }

    // What is asked for, and the text of the entry, but no other button.
    [Fact]
    public async Task LetOnlyWhatItAsksForBeUsed()
    {
        var diary = await ADiary();
        var guide = diary.Guide;
        guide.Start(Chapter("writing"));
        Assert.True(guide.Holds);
        Assert.Equal([GuideTarget.NewEntry], guide.Line!.InUse);

        diary.StartNewEntry();
        Assert.Equal([GuideTarget.EntryText], guide.Line.InUse);
        guide.Next();
        Assert.Equal([GuideTarget.Bold, GuideTarget.EntryText], guide.Line.InUse);

        // A sheet over the entry is left alone.
        diary.Writing!.StartGraph(_ => { });
        Assert.False(guide.Holds);
        diary.Writing.Graph!.Cancel();
        Assert.True(guide.Holds);

        guide.Stop();
        Assert.False(guide.Holds);
    }

    // A line with a button points at things that are not to be pressed now.
    [Fact]
    public void OnlyPointAtTheTargetOfALineWithAButton()
    {
        Assert.Empty(new GuideLine("Free practice asks this too.", GuideTarget.FreePractice, "Next").InUse);
        Assert.Equal([GuideTarget.Undo],
            new GuideLine("Undo takes it back.", GuideTarget.Undo, "Next") { Uses = [GuideTarget.Undo] }.InUse);
    }

    [Fact]
    public async Task HoldNothingForATipOrALineOfHelp()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary();
        diary.StartNewEntry();
        Assert.Equal("Tip", diary.Guide.Heading);
        Assert.False(diary.Guide.Holds);

        diary.Writing!.Cancel();
        diary.Guide.GoTo(HelpTopic.Review);
        Assert.True(diary.Guide.IsShown);
        Assert.False(diary.Guide.Holds);
    }

    [Fact]
    public async Task PutTheSettingsAwayWhichNothingCouldCloseThen()
    {
        var diary = await ADiary();
        diary.OpenSettings();

        diary.Guide.Start(Chapter("writing"));

        Assert.Null(diary.Settings);
    }

    [Fact]
    public async Task LeaveTheReviewBeforeItSpeaksOfTheDiary()
    {
        var diary = await ADiary(AnEntry("One", daysAgo: 30), AnEntry("Two", daysAgo: 30));
        diary.Guide.Start(Chapter("reviewing"));
        diary.StartReview();
        diary.Session!.Reveal();
        await diary.Session.AnswerAsync(ReviewOutcome.Pass);

        diary.Guide.Next();

        Assert.Null(diary.Session);
        Assert.StartsWith("Each time you know an entry", diary.Guide.Line!.Text);
    }

    [Fact]
    public async Task HaveATagTriedBothWays()
    {
        var entry = AnEntry("Q");
        entry.SetTags(TagText.Read("physics"));
        var diary = await ADiary(entry);
        diary.Guide.Start(Chapter("finding"));
        // From Help, where the menu has the tags but no entries to narrow.
        diary.ShowWholeDiary();
        Assert.StartsWith("Press a tag", diary.Guide.Line!.Text);

        diary.Filter.Tags[0].ToggleAlone();
        Assert.StartsWith("Now only its entries show.", diary.Guide.Line.Text);
        diary.Filter.Tags[0].ToggleAlone();

        Assert.Equal([GuideTarget.FilterMenu], diary.Guide.Line.InUse);
        diary.Filter.IsUnfolded = true;
        Assert.StartsWith("What the list shows", diary.Guide.Line.Text);
    }

    [Fact]
    public async Task PickAChapterUpWhereItWasLeft()
    {
        var before = await ADiary();
        before.Guide.Start(Chapter("reviewing"));
        before.Guide.Next();
        before.Guide.Next();
        var left = before.Guide.Line;

        var after = await ADiary();
        after.OpenFullGuide();
        after.Help.Chapters.Single(row => row.Name == "Reviewing").Start();

        Assert.Equal(left, after.Guide.Line);
        Assert.Equal("Full guide, Reviewing", after.Guide.Heading);
    }

    [Fact]
    public async Task BeginAFinishedChapterAfresh()
    {
        var diary = await ADiary();
        diary.Guide.Start(Chapter("capture"));
        while (diary.Guide.Line!.Button != "Done")
            diary.Guide.Next();
        Assert.Null(diary.Guide.StopText);
        // Read to the end is finished, also when something else is opened from there.
        Assert.Contains("capture", _keeper.Finished);

        diary.Guide.Start(Chapter("capture"));

        Assert.Equal(GuideTarget.QuickCapture, diary.Guide.Line!.Target);
        Assert.Equal("Stop here", diary.Guide.StopText);
    }

    [Fact]
    public async Task BeginAfreshWhereAChapterHasFewerStepsNow()
    {
        _keeper.Steps["capture"] = 99;
        var diary = await ADiary();

        diary.Guide.Start(Chapter("capture"));

        Assert.Equal(GuideTarget.QuickCapture, diary.Guide.Line!.Target);
    }

    [Fact]
    public async Task FollowTheScienceChapterAsItIsDone()
    {
        var diary = await ADiary();
        var guide = diary.Guide;
        guide.Start(Chapter("science"));
        Assert.Equal(GuideTarget.NewEntry, guide.Line!.Target);

        diary.StartNewEntry();
        var writing = diary.Writing!;
        Assert.Equal(GuideTarget.Symbols, guide.Line.Target);
        writing.Symbols.IsOpen = true;
        Assert.Equal(HelpTopic.DrawASymbol.How, guide.Line.Text);
        guide.Next();

        Assert.Equal(GuideTarget.Graph, guide.Line.Target);
        writing.StartGraph(written => writing.Body += written);
        Assert.Equal(GuideTarget.PutInText, guide.Line.Target);
        writing.Graph!.Rows[0].Text = "sin(x)/x";
        writing.Graph.Done();
        Assert.StartsWith(HelpTopic.TryOtherNumbers.How, guide.Line.Text);
        guide.Next();
        guide.Next();

        Assert.Equal(GuideTarget.Constants, guide.Line.Target);
        writing.Constants.IsOpen = true;
        Assert.StartsWith("Press one", guide.Line.Text);
        writing.Body += "$c$";

        Assert.Equal(GuideTarget.Molecule, guide.Line.Target);
        writing.StartMolecule(_ => { });
        writing.Molecule!.Cancel();
        Assert.Equal(GuideTarget.Save, guide.Line.Target);

        await writing.SaveAsync();
        Assert.Equal("Done", guide.Line.Button);
        // The entry stays in sight until the chapter is closed.
        Assert.True(diary.ShowsEntries);
    }

    [Fact]
    public async Task GoOnWhereNothingIsReadyToReview()
    {
        var empty = await ADiary();
        empty.Guide.Start(Chapter("reviewing"));
        empty.StartReview();
        Assert.StartsWith("Nothing is ready", empty.Guide.Line!.Text);

        // Going back to the diary is as good as pressing Next.
        empty.Session!.Finish();
        Assert.StartsWith("Each time you know an entry", empty.Guide.Line!.Text);

        empty.Guide.Next();
        Assert.Equal(HelpTopic.HowAReviewIsMixed, empty.Guide.Line!.Text);
    }

    [Fact]
    public async Task FollowAReview()
    {
        var ready = await ADiary(AnEntry("Q", daysAgo: 30));
        ready.Guide.Start(Chapter("reviewing"));
        Assert.Equal(GuideTarget.Review, ready.Guide.Line!.Target);
        ready.StartReview();
        Assert.Equal(GuideTarget.Reveal, ready.Guide.Line.Target);
        ready.Session!.Reveal();
        Assert.Equal(GuideTarget.Answer, ready.Guide.Line.Target);
        await ready.Session.AnswerAsync(ReviewOutcome.Pass);
        Assert.Equal(GuideTarget.Undo, ready.Guide.Line.Target);
    }

    // Tips

    [Fact]
    public async Task ShowATipOnceAndNeverAgain()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary(AnEntry("Q"));
        Assert.False(diary.Guide.IsShown);

        diary.OpenSearch();
        Assert.Equal("Tip", diary.Guide.Heading);
        Assert.Equal(HelpTopic.SearchInPapers.How, diary.Guide.Line!.Text);
        Assert.Equal("OK", diary.Guide.Line.Button);
        Assert.Null(diary.Guide.StopText);

        diary.Guide.Next();
        Assert.False(diary.Guide.IsShown);
        diary.ShowWholeDiary();
        diary.OpenSearch();
        Assert.False(diary.Guide.IsShown);

        // Nor after the app was closed.
        var later = await ADiary(AnEntry("Q"));
        later.OpenSearch();
        Assert.False(later.Guide.IsShown);
    }

    [Fact]
    public async Task SayOverTheFirstReviewHowItIsMixed()
    {
        _keeper.ShowsTips = true;
        var nothingReady = await ADiary(AnEntry("New"));
        nothingReady.StartReview();
        Assert.False(nothingReady.Guide.IsShown);

        var diary = await ADiary(AnEntry("Q", daysAgo: 30));
        diary.StartReview();
        Assert.StartsWith(HelpTopic.HowAReviewIsMixed, diary.Guide.Line!.Text);
        Assert.True(diary.Guide.HasPuff);
        Assert.False(diary.Guide.Holds);

        diary.Session!.Finish();
        diary.StartReview();
        Assert.False(diary.Guide.IsShown);
        Assert.False(diary.Guide.HasPuff);
    }

    // It would lie over Puff, which dances there.
    [Fact]
    public async Task TakeTheTipAboutAReviewAwayAtItsEnd()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary(AnEntry("Q", daysAgo: 30));
        diary.StartReview();

        await diary.Session!.AnswerAsync(ReviewOutcome.Pass);

        Assert.False(diary.Guide.IsShown);
    }

    [Fact]
    public async Task StandWithoutPuffWhereItWalks()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary(new InMemoryEntryStore([AnEntry("Long ago", daysAgo: 365)]));

        diary.OpenLookBack();

        Assert.True(diary.Guide.IsShown);
        Assert.False(diary.Guide.HasPuff);
    }

    [Fact]
    public async Task TakeATipAwayWithWhatItIsAbout()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary();

        diary.StartNewEntry();
        Assert.Equal(HelpTopic.WriteAnEntry.How, diary.Guide.Line!.Text);
        diary.Writing!.Symbols.IsOpen = true;
        Assert.Equal(HelpTopic.DrawASymbol.How, diary.Guide.Line!.Text);
        diary.Writing.Cancel();

        Assert.False(diary.Guide.IsShown);
    }

    [Fact]
    public async Task ShowNoTipsOnceTheyAreOffAndAllOfThemWhenTheyAreOnAgain()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary();
        await diary.Help.SetShowsTipsAsync(false);

        diary.OpenSearch();
        diary.StartNewEntry();
        Assert.False(diary.Guide.IsShown);
        diary.Writing!.Cancel();
        diary.OpenHelp();

        await diary.Help.SetShowsTipsAsync(true);
        diary.OpenSearch();
        Assert.Equal("Tip", diary.Guide.Heading);
    }

    [Fact]
    public async Task ShowNoTipOverAGuideNorAfterIt()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary();

        diary.Guide.StartQuickStart();
        Assert.Equal("Quick start, step 1 of 4", diary.Guide.Heading);
        diary.Guide.Stop();
        diary.Writing!.Cancel();
        diary.StartNewEntry();

        Assert.False(diary.Guide.IsShown);
    }

    // An empty page says itself how to begin.
    [Fact]
    public async Task GiveNoTipOnAnEmptyPage()
    {
        _keeper.ShowsTips = true;
        var diary = await ADiary();

        diary.OpenDailyLog();
        diary.OpenPapers();
        diary.OpenLookBack();

        Assert.False(diary.Guide.IsShown);
        Assert.Empty(_keeper.SeenTips);
    }

    // Help

    [Fact]
    public async Task GoFromHelpToWhereAThingIsDone()
    {
        var diary = await ADiary();
        diary.OpenHelp();
        diary.Help.Words = "hide figure";

        Assert.Single(diary.Help.Topics).Go();

        Assert.NotNull(diary.Writing);
        Assert.Equal("Hide part of a figure", diary.Guide.Heading);
        Assert.Equal(HelpTopic.HidePartOfAFigure.How, diary.Guide.Line!.Text);
    }

    public static TheoryData<string> Topics => [.. HelpTopic.All.Select(topic => topic.Title)];

    [Theory]
    [MemberData(nameof(Topics))]
    public async Task GoToEveryTopicWithoutHarm(string title)
    {
        var diary = await ADiary(AnEntry("Q"));
        var row = diary.Help.Topics.Single(topic => topic.Title == title);

        row.Go();

        if (!row.HasPlace || title == HelpTopic.KeyboardShortcuts.Title)
            Assert.False(diary.Guide.IsShown);
        else
            Assert.Equal((title, row.How), (diary.Guide.Heading, diary.Guide.Line!.Text));
        // Nothing was answered, and nobody is thrown into a review.
        Assert.Null(diary.Session);
        Assert.Single(diary.Entries);
    }

    [Theory]
    [InlineData("backup", "Back up your diary")]
    [InlineData("  PICTURE ", "Add a picture")]
    [InlineData("plot", "Draw a graph")]
    [InlineData("keys", "Keyboard shortcuts")]
    [InlineData("restore entry", "Bring back a deleted entry")]
    [InlineData("dark mode", "Change the colours, or hide Puff")]
    public async Task FindATopicByWordsThatAreNotInItsTitle(string words, string title)
    {
        var help = (await ADiary()).Help;

        help.Words = words;

        Assert.Contains(title, help.Topics.Select(topic => topic.Title));
        Assert.True(help.Topics.Count < HelpTopic.All.Count);
        Assert.False(help.FindsNothing);
    }

    [Fact]
    public async Task SayWhenHelpFindsNothing()
    {
        var help = (await ADiary()).Help;

        help.Words = "submarine";
        Assert.True(help.FindsNothing);

        help.Words = "";
        Assert.Equal(HelpTopic.All.Count, help.Topics.Count);
    }

    [Fact]
    public async Task OpenHelpOnItsOverviewEachTime()
    {
        var diary = await ADiary();
        diary.OpenShortcuts();
        Assert.True(diary.Help.ShowsShortcuts);

        diary.OpenDailyLog();
        diary.OpenHelp();

        Assert.True(diary is { ShowsHelp: true, Help.ShowsOverview: true });
    }

    // DESIGN §5: never a word about what someone did not do.
    [Fact]
    public void NeverSpeakOfBeingLate()
    {
        string[] unkind = ["overdue", "due ", "streak", "missed", "behind schedule", "should have", "forgot"];

        Assert.All(
            HelpTopic.All.Select(topic => topic.How),
            text => Assert.DoesNotContain(unkind, word => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task WriteInQuickStart(DiaryViewModel diary, string question)
    {
        diary.Guide.StartQuickStart();
        diary.Writing!.Title = question;
        await diary.Writing.SaveAsync();
    }

    private static GuideChapter Chapter(string key) => GuideChapter.All.Single(chapter => chapter.Key == key);

    private static Entry AnEntry(string title, int daysAgo = 0) =>
        Entry.Create(title, "Body", Today.AddDays(-daysAgo), Now.AddDays(-daysAgo));

    private static DayLog APost() => DayLog.Create("Snow", Today, Now);

    private Task<DiaryViewModel> ADiary(params Entry[] entries) => ADiary(new InMemoryEntryStore(entries));

    private Task<DiaryViewModel> ADiary(InMemoryEntryStore store) =>
        DiaryViewModel.LoadAsync(
            store, new ManualTimeProvider(Now), new LeitnerScheduler(), LeitnerLadder.Default, new Random(1),
            new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(),
            new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), _keeper);
}
