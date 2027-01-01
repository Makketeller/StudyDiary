// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One thing the app can do, and how. The Help page lists them, the guides
/// borrow their sentences, and some show as a tip too, so that a thing is
/// explained in one place only (ROADMAP).
/// </summary>
/// <param name="Title">What someone wants to do, in their words.</param>
/// <param name="Words">What else they may call it, for the search.</param>
/// <param name="Go">Goes where it is done, or null where there is no one place.</param>
/// <param name="Target">What to press there, or null.</param>
public sealed record HelpTopic(
    string Title, string How, string Words, Action<DiaryViewModel>? Go = null, GuideTarget? Target = null)
{
    // Writing

    public static HelpTopic WriteAnEntry { get; } = new(
        "Write an entry",
        "The question goes on top and the answer below it. Without a question an entry is kept, but never asked.",
        "new add note card flashcard question answer", InNewEntry);

    public static HelpTopic UseTheToolbar { get; } = new(
        "Make text bold, a heading or a list",
        "Select the words and press a button in the toolbar. Beside it you see how it will look.",
        "format italic markdown numbered bullets link style", InNewEntry, GuideTarget.Toolbar);

    public static HelpTopic TagAnEntry { get; } = new(
        "Give an entry tags",
        "Write them under the question with a space between, such as chemistry exam-january.",
        "subject course label category deck folder", InNewEntry, GuideTarget.EntryTags);

    public static HelpTopic AddAPicture { get; } = new(
        "Add a picture",
        "Paste a picture into an entry, drop it there, or press Image in the toolbar.",
        "image photo screenshot figure insert", InNewEntry, GuideTarget.Image);

    public static HelpTopic TakeAScreenshot { get; } = new(
        "Take a screenshot into an entry",
        "Press the frame with a plus beside Image in the toolbar. Inse goes out of the way, and the part of the screen "
            + "you mark lands in the entry.",
        "screen capture snip picture image print", InNewEntry, GuideTarget.Screenshot);

    public static HelpTopic HidePartOfAFigure { get; } = new(
        "Hide part of a figure",
        "Put the picture in the question and press Hide parts. Then draw a box over each part.",
        "picture image cover label occlusion anatomy diagram", InNewEntry, GuideTarget.Image);

    public static HelpTopic WriteAFormula { get; } = new(
        "Write a formula",
        "Press Symbols in the toolbar, or type it between two $ signs.",
        "latex equation maths math chemistry", InNewEntry, GuideTarget.Symbols);

    public static HelpTopic DrawASymbol { get; } = new(
        "Find a symbol by drawing it",
        "Press Draw a symbol and draw it in the box. The ones that look like it show below. Far more can be found "
            + "by searching.",
        "latex sign greek letter handwriting", diary =>
        {
            InNewEntry(diary);
            diary.Writing!.Symbols.IsOpen = true;
        }, GuideTarget.DrawSymbol);

    public static HelpTopic DrawAGraph { get; } = new(
        "Draw a graph",
        "Press Graph to draw one from a formula: a curve, a path, a map, a 3D surface or vectors.",
        "plot curve function diagram polar contour field 2d", InNewEntry, GuideTarget.Graph);

    public static HelpTopic TryOtherNumbers { get; } = new(
        "Try other numbers in a graph",
        "A letter such as the a in sin(a x) gets a slider, and the graph follows it.",
        "slider parameter variable plot animate", InNewEntry, GuideTarget.Graph);

    public static HelpTopic TurnASurface { get; } = new(
        "Turn a 3D graph",
        "Drag a 3D surface to turn it, also in the diary and in review.",
        "rotate surface plot angle view", InNewEntry, GuideTarget.Graph);

    public static HelpTopic UseAConstant { get; } = new(
        "Put in a physical constant",
        "Press Constants, find the one you need, and press it to put its value and unit in the text.",
        "electron mass speed of light planck boltzmann number value unit codata", InNewEntry, GuideTarget.Constants);

    public static HelpTopic DrawAMolecule { get; } = new(
        "Draw a molecule",
        "Press Molecule. Find one by its name, such as caffeine, or start with a ring and build on it.",
        "chemistry structure benzene smiles compound drug", InNewEntry, GuideTarget.Molecule);

    public static HelpTopic ShowCode { get; } = new(
        "Show code in colour",
        "Press the code button in the toolbar and choose the language.",
        "program python matlab c++ snippet", InNewEntry, GuideTarget.Code);

    public static HelpTopic ChangeAnEntry { get; } = new(
        "Change an entry",
        "Choose it in the diary and press Edit. That never changes when it is asked.",
        "edit correct fix rewrite", InTheDiary, GuideTarget.Edit);

    public static HelpTopic WriteFromAnotherProgram { get; } = new(
        "Write from another program",
        "Press Quick capture, or use its shortcut in any program. A small window opens for an entry or a line in the "
            + "daily log.",
        "screenshot shortcut window fast thought", InTheDiary, GuideTarget.QuickCapture);

    // Remembering

    /// <summary>
    /// Which entries a review takes (DESIGN §4). Said by Help, the guide and the
    /// Review button's tooltip, from here so that they cannot disagree.
    /// </summary>
    public const string HowAReviewIsMixed =
        "Half of a review is what has waited longest, the other half is picked at random, and all of it is shuffled.";

    public static HelpTopic Review { get; } = new(
        "Review what is ready",
        "Press Review. Say the answer to yourself, press Reveal, and then Pass or Fail.",
        "study learn repeat session", InTheDiary, GuideTarget.Review);

    public static HelpTopic WhenAnEntryComesBack { get; } = new(
        "When an entry comes back",
        "A new entry comes back the next day. Each Pass makes the wait longer: a week, a month, half a year, a year. A Fail "
            + "starts it over at one day.",
        "algorithm spaced repetition leitner schedule interval box wait", InTheDiary, GuideTarget.Review);

    public static HelpTopic WhatAReviewIsMadeOf { get; } = new(
        "How Inse chooses what to ask",
        HowAReviewIsMixed,
        "algorithm random order oldest mix half", InTheDiary, GuideTarget.Review);

    public static HelpTopic UndoAnAnswer { get; } = new(
        "Undo a wrong Pass or Fail",
        "Press U, or Undo in the corner. The entry is asked again as if nothing happened.",
        "mistake back regret");

    public static HelpTopic PractiseWithoutWaiting { get; } = new(
        "Practise without waiting",
        "Press Free practice. It never changes when an entry comes back.",
        "review train exam cram drill", InTheDiary, GuideTarget.FreePractice);

    public static HelpTopic PractiseOneSubject { get; } = new(
        "Practise only one subject",
        "Press Free practice, and then the subject's tag. Press several to practise them together.",
        "tag tags course filter exam review", InTheDiary, GuideTarget.FreePractice);

    public static HelpTopic ChooseHowLongAReviewIs { get; } = new(
        "Choose how long a review is",
        "Press Settings in the menu and pick how many entries a review has at a time.",
        "session size number short", diary => diary.OpenSettings());

    // Reading and finding

    public static HelpTopic NarrowTheList { get; } = new(
        "Show only some entries",
        "Type words or a tag in the box over the list. The button beside it has more to choose from: days, several tags, "
            + "a paper.",
        "filter sort date untagged", InTheDiary, GuideTarget.FilterMenu);

    public static HelpTopic SearchExactWords { get; } = new(
        "Search for exact words",
        "Put them in quotes, such as \"edge state\".",
        "find phrase quote", diary => diary.OpenSearch());

    public static HelpTopic SearchInPapers { get; } = new(
        "Find something in a paper",
        "Search reads inside your papers too, and opens them on the right page.",
        "pdf text look up", diary => diary.OpenSearch());

    public static HelpTopic WriteInTheLog { get; } = new(
        "Write about my day",
        "Press Write about today in the daily log. A few lines are enough. They can come back when you review "
            + "something you learned that day.",
        "diary journal log today", diary => diary.OpenDailyLog(), GuideTarget.LogWrite);

    public static HelpTopic ReadTheLog { get; } = new(
        "Read my days like a book",
        "The arrows go from day to day, and All days shows every day you wrote on. On an old day, Read on from here "
            + "opens your log as a book.",
        "diary journal log old", diary => diary.OpenDailyLog(), GuideTarget.LogDays);

    public static HelpTopic SeeAnOldDay { get; } = new(
        "See an old day again",
        "Look back shows a day from a week, a month or years ago, another each time. Press a stone for "
            + "the days around it. Nothing in it is a test.",
        "memory past anniversary retrospect", diary => diary.OpenLookBack());

    // Papers

    public static HelpTopic AddAPaper { get; } = new(
        "Add a paper or PDF",
        "Press Add a paper or PDF and choose the file. Papers, books and lecture slides all work.",
        "article book bibtex reference slides", diary => diary.OpenPapers(), GuideTarget.AddPaper);

    public static HelpTopic WriteFromAPaper { get; } = new(
        "Make an entry from a paper",
        "Press Read, then click a paragraph or an equation, or drag around a figure. The entry knows which page "
            + "it came from.",
        "pdf article quote figure source", diary => diary.OpenPapers(), GuideTarget.ReadPaper);

    // Nowhere to go for it: the button is there once something is picked.
    public static HelpTopic KeepAPassageAsAPicture { get; } = new(
        "Fix wrong text from a paper",
        "If the text comes out wrong, as formulas can, press Picture above it. That part of the page is then saved "
            + "as an image, just as it is printed.",
        "equation garbled letters missing symbols pdf passage screenshot", Target: GuideTarget.PassagePicture);

    public static HelpTopic PickWithTheKeyboard { get; } = new(
        "Pick text in a paper with the keyboard",
        "Shift+Down marks a paragraph or an equation, and then hops to the next. Shift+Up goes back. Enter puts it in "
            + "a new entry.",
        "arrow keys shift hop select mark pdf without mouse", diary => diary.OpenPapers(), GuideTarget.ReadPaper);

    // Your data

    public static HelpTopic BackUp { get; } = new(
        "Back up your diary",
        "Choose a folder once, and backups are made there by themselves.",
        "copy save safe usb", diary => diary.OpenYourData(), GuideTarget.BackupFolder);

    public static HelpTopic BringBackAnEntry { get; } = new(
        "Bring back a deleted entry",
        "A deleted entry comes back with its review history, from the copies Inse keeps.",
        "restore undo lost backup removed", diary => diary.OpenYourData(), GuideTarget.LostEntries);

    public static HelpTopic GoBackToACopy { get; } = new(
        "Go back to how the diary was",
        "Choose an earlier copy, or a backup's zip file as it is, without extracting it. The whole diary becomes as it was "
            + "then, and what you have now is kept as a copy first.",
        "restore undo backup earlier version", diary => diary.OpenYourData(), GuideTarget.EarlierCopy);

    public static HelpTopic SaveAsText { get; } = new(
        "Print or read outside Inse",
        "Save as text files writes your entries for any program, with the images beside them.",
        "export markdown text files share", diary => diary.OpenYourData(), GuideTarget.TextFiles);

    public static HelpTopic SeeTheFolder { get; } = new(
        "See where everything is kept",
        "Your whole diary is in one folder on this computer. Nothing is sent anywhere.",
        "privacy cloud location files disk", diary => diary.OpenYourData(), GuideTarget.Folders);

    // The app itself

    public static HelpTopic ChangeTheColours { get; } = new(
        "Change the colours, or hide Puff",
        "Press Settings in the menu and pick a theme. Puff the bird can be turned off there too.",
        "theme dark light mode look bird", diary => diary.OpenSettings());

    public static HelpTopic DressPuff { get; } = new(
        "Give Puff other clothes, or stop the dancing",
        "Press Settings in the menu, and then the button beside Outfits and dances. Puff's birthday is chosen there too, "
            + "whether Puff dresses for it and for holidays without being asked, and whether there are dances and confetti at "
            + "the end of a review.",
        "celebrate animation outfit hat costume dress clothes christmas holiday birthday bird", diary => diary.OpenSettings());

    public static HelpTopic MakeTheTextLarger { get; } = new(
        "Make the text larger or smaller",
        "Press + or − over an entry. Where you write, each box has its own, and Zoom all at the bottom does all three. "
            + "Ctrl and the mouse wheel does it too.",
        "zoom size font big small read eyes", InTheDiary);

    public static HelpTopic MoveInse { get; } = new(
        "Move Inse out of your downloads",
        "Press Settings in the menu. Inse can move its own file to the standard folder, or to one you choose, and "
            + "opens again from there. Your diary stays as it is.",
        "program app file folder location install update version exe", diary => diary.OpenSettings());

    public static HelpTopic UseOnlyTheKeyboard { get; } = new(
        "Do almost everything without the mouse",
        "The arrow keys choose, Enter takes what is chosen, and Esc goes back. That takes you to every page.",
        "keyboard keys arrows navigate move", InTheDiary);

    public static HelpTopic KeyboardShortcuts { get; } = new(
        "Keyboard shortcuts",
        "A shortcut does the same as a button: hold Ctrl and press N, and a new entry opens. They are all on one page.",
        "keys hotkeys", diary => diary.OpenShortcuts());

    /// <summary>Every topic, in the order of the Help page.</summary>
    public static IReadOnlyList<HelpTopic> All { get; } =
    [
        WriteAnEntry, AddAPicture, TakeAScreenshot, HidePartOfAFigure, WriteAFormula, DrawASymbol, DrawAGraph,
        TryOtherNumbers, TurnASurface, UseAConstant,
        DrawAMolecule, UseTheToolbar, ShowCode, TagAnEntry, ChangeAnEntry, WriteFromAnotherProgram,
        Review, WhenAnEntryComesBack, WhatAReviewIsMadeOf, PractiseWithoutWaiting, PractiseOneSubject, ChooseHowLongAReviewIs, UndoAnAnswer,
        NarrowTheList, SearchExactWords, SearchInPapers, WriteInTheLog, ReadTheLog, SeeAnOldDay,
        AddAPaper, WriteFromAPaper, PickWithTheKeyboard, KeepAPassageAsAPicture,
        BackUp, BringBackAnEntry, GoBackToACopy, SaveAsText, SeeTheFolder,
        MakeTheTextLarger, ChangeTheColours, DressPuff, MoveInse, UseOnlyTheKeyboard, KeyboardShortcuts,
    ];

    /// <summary>Whether every one of these words is about it.</summary>
    public bool Matches(string words)
    {
        var text = $"{Title} {How} {Words}";
        return words
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .All(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));
    }

    private static void InNewEntry(DiaryViewModel diary) => diary.StartNewEntry();

    private static void InTheDiary(DiaryViewModel diary) => diary.ShowWholeDiary();
}
