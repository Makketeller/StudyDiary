// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Something said once, the first time a thing is opened. Only what can't be
/// read there already has one: an empty page says itself how to begin.
/// </summary>
/// <param name="Key">What it is remembered by, which never changes.</param>
public sealed record Tip(string Key, HelpTopic Topic, Func<DiaryViewModel, bool> IsOpen)
{
    public static IReadOnlyList<Tip> All { get; } =
    [
        new("writing", HelpTopic.WriteAnEntry,
            diary => diary.Writing is { LogDay: null, IsCoveredBySheet: false }),
        new("symbols", HelpTopic.DrawASymbol,
            diary => diary.Writing is { Symbols.IsOpen: true, IsCoveredBySheet: false }),
        new("dailyLog", HelpTopic.ReadTheLog,
            diary => diary is { IsBrowsing: true, ShowsDailyLog: true, DailyLog: { EarlierDay: not null, ShowsDay: true, Writing: null } }),
        new("papers", HelpTopic.WriteFromAPaper,
            diary => diary is { IsBrowsing: true, ShowsPapers: true, Papers.HasPapers: true }),
        new("passage", HelpTopic.KeepAPassageAsAPicture,
            diary => diary.Reader?.Writing is { CanUseText: true, UsesText: true }),
        new("search", HelpTopic.SearchInPapers, diary => diary is { IsBrowsing: true, ShowsSearch: true }),
        new("lookBack", HelpTopic.SeeAnOldDay,
            diary => diary is { IsBrowsing: true, ShowsLookBack: true, LookBack.HasDay: true }),
        new("review", HelpTopic.WhatAReviewIsMadeOf,
            diary => diary.Session is ReviewViewModel { CurrentEntry: not null }),
    ];
}
