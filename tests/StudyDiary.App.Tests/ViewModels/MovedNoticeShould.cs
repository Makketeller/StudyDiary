// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class MovedNoticeShould
{
    [Fact]
    public void SayHowToOpenTheAppFromNowOn() => Assert.Equal(
        "All done! From now on you open Inse from your app menu. Your diary is as it was.",
        MovedNotice.For("/standard", leftBehind: null, menu: "app menu", captureCommand: null));

    [Fact]
    public void NameTheFolderWhenNoMenuHasTheApp() => Assert.Equal(
        "All done! Inse is in /standard now, and your diary is as it was.",
        MovedNotice.For("/standard", leftBehind: null, menu: null, captureCommand: null));

    [Fact]
    public void NameAFileThatWasLeftBehind() => Assert.EndsWith(
        "throw it away yourself: /stick/Inse",
        MovedNotice.For("/standard", leftBehind: "/stick/Inse", menu: null, captureCommand: null));

    [Fact]
    public void GiveTheNewCommandForAShortcutThatWasSetByHand() => Assert.EndsWith(
        "\"/standard/Inse\" --capture",
        MovedNotice.For("/standard", null, null, captureCommand: "\"/standard/Inse\" --capture"));
}
