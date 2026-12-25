// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The kinds of step the guides are made of. Each knows the way back for
/// someone who went elsewhere in the middle of it.
/// </summary>
internal static class GuideSteps
{
    private const string Next = "Next";

    /// <summary>What an entry can always be written in, whatever the step is about.</summary>
    internal static readonly GuideTarget[] TheText = [GuideTarget.EntryText];

    private static readonly GuideTarget[] TheTextAndCancel = [GuideTarget.EntryText, GuideTarget.Cancel];

    /// <summary>What is asked is read, uncovered and answered, and nothing else.</summary>
    internal static readonly GuideTarget[] TheQuestion = [GuideTarget.Question];

    // A sheet the step knows nothing of, so it leaves all of it alone.
    private static readonly GuideLine FinishThis =
        new("Finish this first, or cancel it, to go on.") { IsFree = true };

    /// <summary>Something to press in the menu, until its page is open.</summary>
    public static GuideStep Open(string text, GuideTarget target, Func<DiaryViewModel, bool> isOpen) =>
        new(diary => () => isOpen(diary) ? null : WayToTheMenu(diary) ?? new GuideLine(text, target));

    /// <summary>Something to know, wherever the reader of it is.</summary>
    public static GuideStep Tell(string text, GuideTarget? target = null, string button = Next) =>
        new(_ => () => new GuideLine(text, target, button));

    /// <summary>The same, where the text depends on what the diary has.</summary>
    public static GuideStep Tell(Func<DiaryViewModel, GuideLine> line) =>
        new(diary => () => WithNext(line(diary)));

    /// <summary>
    /// Something to know while a new entry is open. A sheet over the entry is
    /// finished first.
    /// </summary>
    /// <param name="target">What it is about, which can be tried.</param>
    public static GuideStep TellInEntry(string text, GuideTarget? target = null)
    {
        GuideTarget[] uses = target is { } tried ? [tried, .. TheText] : TheText;
        return InEntry(_ => () => new GuideLine(text, target, Next) { Uses = uses });
    }

    /// <summary>
    /// A step in an open entry. Without one it asks for one, and begins again
    /// when it is there.
    /// </summary>
    public static GuideStep InEntry(Func<WritingViewModel, Func<GuideLine?>> begin, bool mayBeCovered = false) =>
        new(diary =>
        {
            WritingViewModel? writing = null;
            Func<GuideLine?>? look = null;

            return () =>
            {
                if (diary.Writing is not { LogDay: null } open)
                    return WayToTheMenu(diary) ?? new GuideLine("Press New entry to go on.", GuideTarget.NewEntry);

                if (open.IsCoveredBySheet && !mayBeCovered)
                    return FinishThis;

                if (open != writing)
                    (writing, look) = (open, begin(open));
                return look!();
            };
        });

    /// <summary>
    /// A sheet over the entry, such as the graph's: how to open it, then what
    /// to do there, until it is closed again.
    /// </summary>
    public static GuideStep SheetInEntry(
        string open, GuideTarget button, Func<WritingViewModel, bool> isOpen, string there) =>
        InEntry(
            writing =>
            {
                var wasOpen = false;
                return () =>
                {
                    if (isOpen(writing))
                    {
                        wasOpen = true;
                        return new GuideLine(there, GuideTarget.PutInText) { IsFree = true };
                    }

                    return wasOpen ? null : new GuideLine(open, button);
                };
            },
            mayBeCovered: true);

    /// <summary>The end of a chapter that was about an entry.</summary>
    public static GuideStep SaveOrCancel(string text) =>
        new(diary => () => diary.Writing is { } writing ? SaveOrCancelLine(writing, text) : null);

    /// <summary>The same for any sheet that is written in.</summary>
    public static GuideLine SaveOrCancelLine(WritingViewModel writing, string text) =>
        writing.IsCoveredBySheet ? FinishThis : new(text, GuideTarget.Save) { Uses = TheTextAndCancel };

    /// <summary>
    /// Something to know on a page. Elsewhere it says how to get back there.
    /// </summary>
    public static GuideStep TellOn(
        string page, GuideTarget button, Func<DiaryViewModel, bool> isOpen, Func<DiaryViewModel, GuideLine> line) =>
        new(diary => () => WayToTheMenu(diary)
            ?? (isOpen(diary) ? WithNext(line(diary)) : new GuideLine($"Press {page} to go on.", button)));

    /// <summary>
    /// What must be closed before the menu can be used, or null when it can.
    /// </summary>
    public static GuideLine? WayToTheMenu(DiaryViewModel diary) =>
        diary.Reader is { } reader ? new GuideLine($"Press {reader.BackText} at the top to go on.", GuideTarget.LeaveReader)
        : diary.Session is not null ? new GuideLine("Press Esc to go on.") { IsFree = true }
        : diary.IsBrowsing ? null
        : FinishThis;

    private static GuideLine WithNext(GuideLine line) => line with { Button = line.Button ?? Next };
}
