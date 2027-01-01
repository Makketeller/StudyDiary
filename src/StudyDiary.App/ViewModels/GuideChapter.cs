// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A chapter of the full guide: a minute or two in the user's own diary, in
/// any order (ROADMAP).
/// </summary>
/// <param name="Key">What it is remembered by, which never changes.</param>
/// <param name="About">What is in it, in a few words.</param>
public sealed record GuideChapter(string Key, string Name, string About, ImmutableArray<GuideStep> Steps)
{
    private static readonly GuideStep OpenAnEntry = GuideSteps.Open(
        "Press New entry. You can cancel it at the end, so write whatever you like.",
        GuideTarget.NewEntry, diary => diary.Writing is { LogDay: null });

    private static readonly GuideStep SaveOrCancel =
        GuideSteps.SaveOrCancel("Save this entry, or cancel it if it was only a try.");

    private static readonly GuideTarget[] TheSymbols = [GuideTarget.SymbolPanel, GuideTarget.EntryText];
    private static readonly GuideTarget[] TheConstants = [GuideTarget.ConstantPanel];
    private static readonly GuideTarget[] TheSearchBox = [GuideTarget.SearchWords];
    private static readonly GuideTarget[] QuickCapture = [GuideTarget.QuickCapture];
    private static readonly GuideTarget[] TheUndo = [GuideTarget.Undo];
    private static readonly GuideTarget[] AnyPaper = [GuideTarget.PaperList, GuideTarget.ReadPaper];

    // Below the steps it is made of: static fields are set from the top down.
    public static IReadOnlyList<GuideChapter> All { get; } =
    [
        new("writing", "Writing", "Toolbar, tags, pictures",
        [
            OpenAnEntry,
            GuideSteps.TellInEntry(HelpTopic.WriteAnEntry.How),
            GuideSteps.InEntry(writing => () => IsBold(writing)
                ? null
                : new GuideLine("Write a few words, select one of them, and press B.", GuideTarget.Bold)
                {
                    Uses = GuideSteps.TheText,
                }),
            GuideSteps.TellInEntry(
                "The other buttons work the same way: headings, lists, links and code. On the right you see how it "
                    + "will look.",
                GuideTarget.Toolbar),
            GuideSteps.TellInEntry(
                "Tags go under the question, with a space between, such as chemistry exam-january. They let you "
                    + "find and practise one subject.",
                GuideTarget.EntryTags),
            GuideSteps.TellInEntry(HelpTopic.AddAPicture.How, GuideTarget.Image),
            SaveOrCancel,
            End("That was writing. An entry can be changed whenever you like: choose it and press Edit."),
        ]),

        new("science", "Science", "Symbols, graphs, constants, molecules",
        [
            OpenAnEntry,
            GuideSteps.InEntry(writing => () => writing.Symbols.IsOpen
                ? new GuideLine(HelpTopic.DrawASymbol.How, GuideTarget.DrawSymbol, "Next") { Uses = TheSymbols }
                : new GuideLine("Press Symbols. They build formulas, and you never need to know a code.",
                    GuideTarget.Symbols)),
            GuideSteps.SheetInEntry(
                HelpTopic.DrawAGraph.How, GuideTarget.Graph, writing => writing.Graph is not null,
                "Pick a kind of graph at the top. Type a formula, or click a ready-made one. Then press Put in the "
                    + "text."),
            GuideSteps.TellInEntry(HelpTopic.TryOtherNumbers.How + " " + HelpTopic.TurnASurface.How),
            GuideSteps.TellInEntry(
                "The entry keeps the formula, not a picture. Change, under a graph, opens it again."),
            GuideSteps.InEntry(PutInAConstant),
            GuideSteps.SheetInEntry(
                HelpTopic.DrawAMolecule.How, GuideTarget.Molecule, writing => writing.Molecule is not null,
                "Try a name, such as caffeine. Click an atom to add something to it. Then press Put in the text."),
            SaveOrCancel,
            End("That was science. All of it works in the question too."),
        ]),

        new("reviewing", "Reviewing", "Pass, Fail, hiding parts of a figure",
        [
            new(TryAReview),
            new(SayWhatPassDoes),
            GuideSteps.Tell(HelpTopic.HowAReviewIsMixed, GuideTarget.Review),
            GuideSteps.Tell(
                "Nothing here is ever late. What is ready waits for you, also after a long holiday."),
            GuideSteps.Tell(
                "Free practice asks without waiting, and never changes when an entry comes back. Good before an exam.",
                GuideTarget.FreePractice),
            GuideSteps.Tell(
                "A figure can be asked too. " + HelpTopic.HidePartOfAFigure.How),
            End("That was reviewing. A few minutes when you have them is enough."),
        ]),

        new("log", "Daily log and looking back", "Your days, and old ones again",
        [
            GuideSteps.Open("Press Daily log.", GuideTarget.DailyLog, diary => diary.ShowsDailyLog),
            new(WriteInTheLog),
            GuideSteps.Tell(
                "There is nothing to learn in a log, so it is never asked. But when you review something from this "
                    + "day, these lines can come back with it."),
            GuideSteps.Open("Press Look back.", GuideTarget.LookBack, diary => diary.ShowsLookBack),
            GuideSteps.TellOn("Look back", GuideTarget.LookBack, diary => diary.ShowsLookBack, diary =>
                new GuideLine(diary.LookBack.HasDay
                    ? HelpTopic.SeeAnOldDay.How
                    : "In a week the first of your days comes back here, then after a month, and after a year.")),
            End("That was the daily log. Miss as many days as you like. It never counts them."),
        ]),

        new("papers", "Papers", "Read them, and write entries from them",
        [
            GuideSteps.Open("Press Papers.", GuideTarget.Papers, diary => diary.ShowsPapers),
            new(AddAPaper),
            new(ReadAPaper),
            new(KeepItAsAPicture),
            new(KeepThePassage),
            new(diary => () => diary.Reader is null ? null : GuideSteps.WayToTheMenu(diary)),
            GuideSteps.Tell(
                "An entry from a paper has the paper's name under its question. Press that, and the paper opens on "
                    + "the same page."),
            End("That was papers. Next time, a paper opens where you stopped reading."),
        ]),

        new("finding", "Finding things", "Tags, the filter, search",
        [
            new(TryATag),
            new(UnfoldTheFilter),
            GuideSteps.TellOn("Diary", GuideTarget.Diary, diary => diary.ShowsEntries, _ => new GuideLine(
                "What the list shows is also what Free practice asks. So one tag is one subject to practise.",
                GuideTarget.FreePractice)),
            GuideSteps.Open("Press Search. It looks through everything at once.", GuideTarget.Search,
                diary => diary.ShowsSearch),
            GuideSteps.TellOn("Search", GuideTarget.Search, diary => diary.ShowsSearch, _ => new GuideLine(
                HelpTopic.SearchInPapers.How + " Try a word from one of your entries.") { Uses = TheSearchBox }),
            End("That was finding things."),
        ]),

        new("capture", "Quick capture", "From any program",
        [
            GuideSteps.Tell(_ => new GuideLine(HelpTopic.WriteFromAnotherProgram.How, GuideTarget.QuickCapture)
            {
                Uses = QuickCapture,
            }),
            GuideSteps.Tell(diary => new GuideLine(diary.CaptureKeys is { } keys
                ? $"{keys} opens it from any program, also while Inse is closed. The window has a button to change "
                    + "that."
                : "The window has a button to choose a keyboard shortcut. That opens it from any program, also while "
                    + "Inse is closed.")),
            GuideSteps.Tell(
                "It can take a screenshot too, for a figure or an equation you have in front of you."),
            End("That was quick capture. What you write there is in your diary when you come back."),
        ]),

        new("keyboard", "The keyboard", "Almost everything without the mouse",
        [
            GuideSteps.Open(
                "Hold Ctrl and press N. That does the same as New entry. A button shows its shortcut when the mouse "
                    + "rests on it.",
                GuideTarget.NewEntry, diary => diary.Writing is { LogDay: null }),
            GuideSteps.InEntry(writing => () => IsBold(writing)
                ? null
                : new GuideLine(
                    "Write a word, and select it with Ctrl+Shift+Left. Then press Ctrl+B to make it bold.",
                    GuideTarget.Bold)
                {
                    Uses = GuideSteps.TheText,
                }),
            GuideSteps.SaveOrCancel("Ctrl+Enter saves this entry, and Esc cancels it. Press one of them."),
            GuideSteps.Open("Ctrl and a number opens a page in the menu. Press Ctrl+5 for Search.", GuideTarget.Search,
                diary => diary.ShowsSearch),
            GuideSteps.Open("Now press Ctrl+1, and you are back in the diary.", GuideTarget.Diary,
                diary => diary.ShowsEntries),
            new(ChooseWithTheArrows),
            GuideSteps.Tell(
                "In a review, Space reveals the answer. Then 1 is Pass and 2 is Fail, or choose with the arrow keys."),
            GuideSteps.Tell("A paper can be read this way too. " + HelpTopic.PickWithTheKeyboard.How),
            End("That was the keyboard. F1 opens Help from anywhere, and every shortcut is on one page there."),
        ]),

        new("data", "Your data", "Backups, and getting something back",
        [
            GuideSteps.Open("Press Your data.", GuideTarget.YourData, diary => diary.ShowsYourData),
            OnYourData(HelpTopic.SeeTheFolder),
            OnYourData(HelpTopic.BackUp, " A USB stick or another disk is best."),
            OnYourData(HelpTopic.BringBackAnEntry),
            OnYourData(HelpTopic.GoBackToACopy),
            End("That was your data. It is yours, and it stays with you."),
        ]),
    ];

    /// <summary>The chapter as the guide's box runs it.</summary>
    public Guide AsGuide() => new(GuideKind.Chapter, $"Full guide, {Name}", Steps, Key);

    private static GuideStep End(string text) => GuideSteps.Tell(text, button: "Done");

    private static GuideStep OnYourData(HelpTopic topic, string more = "") =>
        GuideSteps.TellOn("Your data", GuideTarget.YourData, diary => diary.ShowsYourData,
            _ => new GuideLine(topic.How + more, topic.Target));

    // Tried where there is another entry to go to, and otherwise only told. Next is
    // there too, for one whose keyboard is somewhere else on the page.
    private static Func<GuideLine?> ChooseWithTheArrows(DiaryViewModel diary)
    {
        var chosen = diary.SelectedEntry?.Id;
        return () => GuideSteps.WayToTheMenu(diary)
            ?? (!diary.ShowsEntries ? new GuideLine("Press Diary to go on.", GuideTarget.Diary)
                : diary.SelectedEntry is { } now && now.Id != chosen ? null
                : new GuideLine(
                    HelpTopic.UseOnlyTheKeyboard.How + (diary.Entries.Count > 1 ? " Press Down to try it." : ""),
                    Button: "Next"));
    }

    private static bool IsBold(WritingViewModel writing) =>
        writing.Title.Contains("**", StringComparison.Ordinal) || writing.Body.Contains("**", StringComparison.Ordinal);

    // Over once a constant is in the text. Only the panel can be used until then,
    // so nothing else can have changed it.
    private static Func<GuideLine?> PutInAConstant(WritingViewModel writing)
    {
        var before = (writing.Title, writing.Body);
        return () => (writing.Title, writing.Body) != before ? null
            : writing.Constants.IsOpen
                ? new GuideLine("Press one to put it in the text, with its unit.") { Uses = TheConstants }
                : new GuideLine("Press Constants for numbers such as the mass of an electron.", GuideTarget.Constants);
    }

    // A real review of what is ready, which in a young diary may be nothing. Going
    // back to the diary from there is as good an answer as Next.
    private static Func<GuideLine?> TryAReview(DiaryViewModel diary)
    {
        var hasSeenIt = false;
        return () =>
        {
            hasSeenIt |= diary.Session is ReviewViewModel { LatestAnswer: not null }
                or ReviewViewModel { IsSessionOver: true };
            return diary.Session switch
            {
                ReviewViewModel { LatestAnswer: not null } => new GuideLine(
                    "That is all of it. If you pressed the wrong one, Undo takes it back.", GuideTarget.Undo, "Next")
                {
                    Uses = TheUndo,
                },
                ReviewViewModel { IsSessionOver: true } => new GuideLine(
                    "Nothing is ready right now, and that is fine. Entries come back by themselves, each in its own "
                        + "time.",
                    Button: "Next"),
                ReviewViewModel { CanReveal: true } =>
                    new GuideLine("Say the answer to yourself first. Then press Reveal.", GuideTarget.Reveal)
                    {
                        Uses = GuideSteps.TheQuestion,
                    },
                ReviewViewModel => new GuideLine(
                    "Press Pass if you knew it, and it waits longer. Press Fail if not, and it comes back sooner.",
                    GuideTarget.Answer)
                {
                    Uses = GuideSteps.TheQuestion,
                },
                _ when hasSeenIt => null,
                _ => GuideSteps.WayToTheMenu(diary) ?? new GuideLine(
                    "Press Review. It asks what is ready to come back, one entry at a time.", GuideTarget.Review),
            };
        };
    }

    // The rest is about the diary, so the review is put away. What it did not get
    // to stays ready.
    private static Func<GuideLine?> SayWhatPassDoes(DiaryViewModel diary)
    {
        diary.Session?.Finish();

        return () => new GuideLine(
            "Each time you know an entry, it waits longer before it comes back: days at first, then weeks, then "
                + "months. You don't have to keep track of any of it.",
            Button: "Next");
    }

    private static Func<GuideLine?> WriteInTheLog(DiaryViewModel diary)
    {
        var hasOpened = false;
        return () =>
        {
            if (diary.DailyLog.Writing is { } writing)
            {
                hasOpened = true;
                return GuideSteps.SaveOrCancelLine(writing, "Write a line about today and press Save, or cancel it.");
            }

            return hasOpened ? null
                : GuideSteps.WayToTheMenu(diary)
                ?? (diary.ShowsDailyLog
                    ? new GuideLine("Press Write about today for a few lines about your day.", GuideTarget.LogWrite)
                    : new GuideLine("Press Daily log to go on.", GuideTarget.DailyLog));
        };
    }

    private static Func<GuideLine?> AddAPaper(DiaryViewModel diary)
    {
        var hasOpened = false;
        return () =>
        {
            if (diary.PaperSheet is not null)
            {
                hasOpened = true;
                return new GuideLine("Choose a PDF from your computer, write its title and press Add. Or cancel it.")
                {
                    IsFree = true,
                };
            }

            return hasOpened ? null
                : GuideSteps.WayToTheMenu(diary)
                ?? (diary.ShowsPapers
                    ? new GuideLine(HelpTopic.AddAPaper.How, GuideTarget.AddPaper)
                    : new GuideLine("Press Papers to go on.", GuideTarget.Papers));
        };
    }

    private static Func<GuideLine?> ReadAPaper(DiaryViewModel diary) => () =>
        diary.Reader?.Writing.HasPassage == true ? null
        : diary.Reader is not null
            ? new GuideLine(
                "Click a paragraph or an equation, or drag around a figure. It goes into a new entry at the side. With "
                    + "the keyboard, Shift+Down hops from one to the next, and Enter takes it.")
            {
                IsFree = true,
            }
            : GuideSteps.WayToTheMenu(diary)
            ?? (!diary.ShowsPapers ? new GuideLine("Press Papers to go on.", GuideTarget.Papers)
                : diary.Papers.HasPapers
                    ? new GuideLine("Choose a paper with a PDF and press Read.", GuideTarget.ReadPaper, "Next")
                    {
                        Uses = AnyPaper,
                    }
                : new GuideLine(
                    "With a PDF here, Read opens it beside a place to write. Click a paragraph, and it goes into a "
                        + "new entry.",
                    Button: "Next"));

    // Tried where there is text to try it on, and otherwise only told.
    private static Func<GuideLine?> KeepItAsAPicture(DiaryViewModel diary) => () =>
        diary.Reader?.Writing is { CanUseText: true } writing
            ? writing.UsesText
                ? new GuideLine(HelpTopic.KeepAPassageAsAPicture.How + " Try it.", GuideTarget.PassagePicture) { Uses = GuideSteps.TheText }
                : null
            : new GuideLine(HelpTopic.KeepAPassageAsAPicture.How, GuideTarget.PassagePicture, "Next");

    private static Func<GuideLine?> KeepThePassage(DiaryViewModel diary) => () =>
        diary.Reader?.Writing is { HasPassage: true } writing
            ? GuideSteps.SaveOrCancelLine(writing, "Write what it should ask you and press Save, or cancel it.")
            : null;

    private static Func<GuideLine?> UnfoldTheFilter(DiaryViewModel diary) => () =>
        GuideSteps.WayToTheMenu(diary)
        ?? (!diary.ShowsEntries ? new GuideLine("Press Diary to go on.", GuideTarget.Diary)
            : diary.Filter.IsUnfolded ? null
            : new GuideLine(HelpTopic.NarrowTheList.How + " Press it.", GuideTarget.FilterMenu));

    private static Func<GuideLine?> TryATag(DiaryViewModel diary)
    {
        var hasPressed = false;
        return () =>
        {
            if (GuideSteps.WayToTheMenu(diary) is { } way)
                return way;
            if (!diary.ShowsEntries)
                return new GuideLine("Press Diary to go on.", GuideTarget.Diary);
            if (!diary.Filter.HasTags)
                return new GuideLine(
                    "Your entries have no tags yet. Once they have, the tags are in the menu, and pressing one shows "
                        + "only its entries.",
                    Button: "Next");

            if (diary.Filter.Tags.Any(tag => tag.IsWanted))
            {
                hasPressed = true;
                return new GuideLine("Now only its entries show. Press it again to see them all.", GuideTarget.Tags);
            }

            return hasPressed ? null
                : new GuideLine("Press a tag in the menu to see only its entries.", GuideTarget.Tags);
        };
    }
}
