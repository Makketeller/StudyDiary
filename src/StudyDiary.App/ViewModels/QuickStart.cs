// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The first minute: write an entry, see it in the diary, practise it, meet the
/// daily log. The entry is the user's own and stays (ROADMAP).
/// </summary>
internal static class QuickStart
{
    public static Guide Make() =>
        new(GuideKind.QuickStart, "Quick start", [new(Write), new(SeeIt), new(Practise), new(MeetTheLog)]);

    // Over with a new entry that can be asked about. One saved without a
    // question is a normal thing to do, but there is nothing to practise.
    private static Func<GuideLine?> Write(DiaryViewModel diary)
    {
        var before = diary.Entries.Select(entry => entry.Id).ToHashSet();
        diary.ShowWholeDiary();
        diary.StartNewEntry();

        return () =>
        {
            if (diary.Entries.Any(entry => IsNew(entry) && entry.HasQuestion))
                return null;

            var isSaved = diary.Entries.Any(IsNew);
            return diary.Writing switch
            {
                { LogDay: null, IsCoveredBySheet: false } writing => InTheSheet(writing) with { Uses = GuideSteps.TheText },
                null when isSaved && diary.SelectedEntry is { } selected && IsNew(selected) =>
                    GuideSteps.WayToTheMenu(diary) ?? new GuideLine(
                        "It is saved, but without a question it is never asked. Press Edit to give it one.",
                        GuideTarget.Edit),
                _ => GuideSteps.WayToTheMenu(diary)
                    ?? new GuideLine("Press New entry to go on.", GuideTarget.NewEntry),
            };
        };

        bool IsNew(Entry entry) => !before.Contains(entry.Id);
    }

    private static GuideLine InTheSheet(WritingViewModel writing)
    {
        var hasQuestion = !string.IsNullOrWhiteSpace(writing.Title);
        var hasAnswer = !string.IsNullOrWhiteSpace(writing.Body);

        return (hasQuestion, hasAnswer) switch
        {
            (true, true) => new GuideLine("Good. Press Save, and it is yours to keep.", GuideTarget.Save),
            (false, true) => new GuideLine("Now a question on top that this answers."),
            _ => new GuideLine(
                "Write one thing you learned lately, as a question and its answer. It can be small."),
        };
    }

    private static Func<GuideLine?> SeeIt(DiaryViewModel diary) => () =>
        diary.Session is PracticeViewModel ? null
        : GuideSteps.WayToTheMenu(diary)
        ?? new GuideLine(
            "Here it is, in your diary. Now see if you remember it: press Free practice.",
            GuideTarget.FreePractice);

    private static Func<GuideLine?> Practise(DiaryViewModel diary)
    {
        var hasAnswered = false;

        return () =>
        {
            hasAnswered |= diary.Session?.LatestAnswer is not null;

            return hasAnswered
                ? new GuideLine(
                    "That is how a review works. Tomorrow this entry comes back on its own. Each time you know "
                        + "it, the wait grows longer.",
                    Button: "Next")
                : diary.Session switch
                {
                    PracticeViewModel { CanReveal: true } =>
                        new GuideLine("Say the answer to yourself first. Then press Reveal.", GuideTarget.Reveal)
                        {
                            Uses = GuideSteps.TheQuestion,
                        },
                    PracticeViewModel { IsSessionOver: false } => new GuideLine(
                        "Did you know it? Press Pass or Fail. Practice changes nothing, and in a review Fail only "
                            + "means you see it again sooner.",
                        GuideTarget.Answer)
                    {
                        Uses = GuideSteps.TheQuestion,
                    },
                    _ => GuideSteps.WayToTheMenu(diary)
                        ?? new GuideLine("Press Free practice to go on.", GuideTarget.FreePractice),
                };
        };
    }

    private static Func<GuideLine?> MeetTheLog(DiaryViewModel diary)
    {
        diary.Session?.Finish();

        return () => diary.ShowsDailyLog
            ? new GuideLine(
                "This is the daily log. When you review what you learned today, this day can come back with it, "
                    + "even years from now.",
                Button: "Done")
            : GuideSteps.WayToTheMenu(diary)
                ?? new GuideLine("One more thing. Press Daily log.", GuideTarget.DailyLog);
    }
}
