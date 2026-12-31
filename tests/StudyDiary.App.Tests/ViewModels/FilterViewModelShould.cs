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

namespace StudyDiary.App.Tests.ViewModels;

public class FilterViewModelShould
{
    // A Friday, at 00:30 local time while it is still Thursday in UTC.
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 0, 30, 0, TimeSpan.FromHours(2));
    private static readonly DateOnly Today = new(2026, 10, 9);

    private readonly ManualTimeProvider _clock = new(Now);
    private int _changes;

    private FilterViewModel AFilter(params string[] tags)
    {
        var filter = new FilterViewModel(_clock, changed: () => _changes++);
        filter.OfferTagsOf([AnEntry(tags: tags)]);
        return filter;
    }

    private static Entry AnEntry(
        string title = "Q", string body = "A", DateOnly? on = null, params string[] tags)
    {
        var entry = Entry.Create(title, body, on ?? Today, Now);
        entry.SetTags(tags.Select(name => new Tag(name)));
        return entry;
    }

    private static void Want(FilterViewModel filter, string tag) => Choice(filter, tag).Turn();

    private static void LeaveOut(FilterViewModel filter, string tag)
    {
        Want(filter, tag);
        Choice(filter, tag).Turn();
    }

    private static TagChoice Choice(FilterViewModel filter, string tag) =>
        filter.Tags.Single(choice => choice.Tag == new Tag(tag));

    private static void Choose(DayFilterViewModel days, DayRange range) =>
        days.Selected = days.Choices.Single(choice => choice.Range == range);

    [Fact]
    public void LetEverythingThroughUntilSomethingIsAsked()
    {
        var filter = AFilter("physics");

        Assert.True(filter.Matches(AnEntry()));
        Assert.False(filter.IsOn);
        Assert.Null(filter.Description);
    }

    [Fact]
    public void AskForEveryWantedTag()
    {
        var filter = AFilter("physics", "exam");
        Want(filter, "physics");
        Want(filter, "exam");

        Assert.True(filter.Matches(AnEntry(tags: ["exam", "physics", "lab"])));
        Assert.False(filter.Matches(AnEntry(tags: ["physics"])));
        Assert.Equal("Filter: #exam and #physics", filter.Description);
    }

    [Fact]
    public void AskForOneOfTheWantedTagsWhenAnyWillDo()
    {
        var filter = AFilter("physics", "exam");
        Want(filter, "physics");
        Want(filter, "exam");

        filter.AnyTagWillDo = true;

        Assert.True(filter.Matches(AnEntry(tags: ["physics"])));
        Assert.False(filter.Matches(AnEntry(tags: ["lab"])));
        Assert.Equal("Filter: #exam or #physics", filter.Description);
    }

    [Fact]
    public void LeaveOutAnUnwantedTag()
    {
        var filter = AFilter("physics", "lab");
        Want(filter, "physics");
        LeaveOut(filter, "lab");

        Assert.True(filter.Matches(AnEntry(tags: ["physics"])));
        Assert.False(filter.Matches(AnEntry(tags: ["physics", "lab"])));
        Assert.Equal("Filter: #physics, not #lab", filter.Description);
    }

    [Fact]
    public void NotCompareTheCapitalsOfTags()
    {
        var filter = AFilter("DFT");
        Want(filter, "DFT");

        Assert.True(filter.Matches(AnEntry(tags: ["dft"])));
    }

    [Fact]
    public void AskForEntriesWithoutTags()
    {
        var filter = AFilter("physics");

        filter.IsUntagged = true;

        Assert.True(filter.Matches(AnEntry()));
        Assert.False(filter.Matches(AnEntry(tags: ["physics"])));
        Assert.Equal("Filter: no tags", filter.Description);
    }

    [Fact]
    public void AskForEntriesWithoutAQuestion()
    {
        var filter = AFilter();

        filter.IsWithoutQuestion = true;

        Assert.True(filter.Matches(Entry.Create("", "A thought", Today, Now)));
        Assert.False(filter.Matches(Entry.Create("Q", "A", Today, Now)));
        Assert.Equal("Filter: without a question", filter.Description);

        filter.Clear();
        Assert.False(filter.IsWithoutQuestion);
    }

    // Together they would ask for what no entry can be.
    [Fact]
    public void LetGoOfWantedTagsForUntaggedAndTheOtherWayRound()
    {
        var filter = AFilter("physics", "lab");
        Want(filter, "physics");

        filter.IsUntagged = true;
        Assert.Equal(TagUse.Ignored, Choice(filter, "physics").Use);

        Want(filter, "lab");
        Assert.False(filter.IsUntagged);
    }

    [Fact]
    public void TurnATagFromWantedToUnwantedToIgnored()
    {
        var filter = AFilter("lab");
        var lab = Choice(filter, "lab");

        lab.Turn();
        Assert.Equal((TagUse.Wanted, "#lab"), (lab.Use, lab.Label));
        lab.Turn();
        Assert.Equal((TagUse.Unwanted, "not #lab"), (lab.Use, lab.Label));
        lab.Turn();
        Assert.Equal((TagUse.Ignored, "#lab"), (lab.Use, lab.Label));
    }

    [Fact]
    public void SwitchToAnotherTagAloneAndOffAgain()
    {
        var filter = AFilter("physics", "lab", "exam");
        LeaveOut(filter, "exam");
        Choice(filter, "physics").ToggleAlone();
        Assert.Equal("Filter: #physics", filter.Description);

        Choice(filter, "lab").ToggleAlone();
        Assert.Equal("Filter: #lab", filter.Description);

        Choice(filter, "lab").ToggleAlone();
        Assert.False(filter.IsOn);
    }

    [Theory]
    [InlineData("bragg", true)]
    [InlineData("LATTICE bragg", true)]
    [InlineData("bragg phonon", false)]
    [InlineData("  ", true)]
    [InlineData("#phys", true)]
    [InlineData("#ysics", false)]
    [InlineData("physics", true)]
    [InlineData("ysics bragg", true)]
    [InlineData("chemistry", false)]
    [InlineData("#include", true)]
    public void LookForEveryWordInTheTitleTheBodyOrTheTags(string words, bool expected)
    {
        var filter = AFilter();
        var entry = AnEntry("Bragg's law", "The lattice planes.\n#include <x>", tags: ["physics"]);

        filter.Words = words;

        Assert.Equal(expected, filter.Matches(entry));
    }

    // Its file name is random digits, which nobody sees.
    [Theory]
    [InlineData("plot", true)]
    [InlineData("sketch", true)]
    [InlineData("around", true)]
    [InlineData("9d1", false)]
    [InlineData("png", false)]
    public void FindAnImageByItsLabelOnly(string words, bool expected)
    {
        var filter = AFilter();
        var entry = AnEntry(
            "Which ![sketch](b4f2c9d1b07e.png)?", @"Words around ![plot \[final\]](a3f2c9d1b07e.png) it.", tags: []);

        filter.Words = words;

        Assert.Equal(expected, filter.Matches(entry));
    }

    // Where the parts are is written after the file name, in percent.
    [Theory]
    [InlineData("phases", true)]
    [InlineData("hidden", false)]
    [InlineData("25", false)]
    public void PassOverTheHiddenPartsOfAnImage(string words, bool expected)
    {
        var filter = AFilter();
        var entry = AnEntry("Which?", "![phases](a3f2c9d1b07e.png \"hidden: 12.5 25 20 8\")", tags: []);

        filter.Words = words;

        Assert.Equal(expected, filter.Matches(entry));
    }

    [Theory]
    [InlineData(DayRange.Today, "2026-10-09", "2026-10-08")]
    [InlineData(DayRange.ThisWeek, "2026-10-05", "2026-10-04")]
    [InlineData(DayRange.OverAMonthAgo, "2026-09-08", "2026-09-09")]
    [InlineData(DayRange.OverSixMonthsAgo, "2026-04-08", "2026-04-09")]
    [InlineData(DayRange.OverAYearAgo, "2025-10-08", "2025-10-09")]
    public void AskWhenAnEntryWasWritten(DayRange range, string inside, string outside)
    {
        var filter = AFilter();

        Choose(filter.Written, range);

        Assert.True(filter.Matches(AnEntry(on: DateOnly.Parse(inside))));
        Assert.False(filter.Matches(AnEntry(on: DateOnly.Parse(outside))));
    }

    [Fact]
    public void CountASundayAsTheEndOfItsWeek()
    {
        _clock.Advance(TimeSpan.FromDays(2));
        var filter = AFilter();

        Choose(filter.Written, DayRange.ThisWeek);

        Assert.True(filter.Matches(AnEntry(on: new DateOnly(2026, 10, 5))));
        Assert.False(filter.Matches(AnEntry(on: new DateOnly(2026, 10, 4))));
    }

    [Fact]
    public void AskForOneDayOnlyOnceItIsPicked()
    {
        var filter = AFilter();
        Choose(filter.Written, DayRange.OneDay);
        Assert.False(filter.IsOn);
        Assert.True(filter.Matches(AnEntry()));

        filter.Written.FirstDay = new DateTime(2026, 10, 3);

        Assert.True(filter.Matches(AnEntry(on: new DateOnly(2026, 10, 3))));
        Assert.False(filter.Matches(AnEntry(on: new DateOnly(2026, 10, 4))));
        Assert.Equal("Filter: written on 3 October 2026", filter.Description);
    }

    [Theory]
    [InlineData(1, 3, "written between 1 October 2026 and 3 October 2026", false, true, true, false)]
    [InlineData(3, 1, "written between 1 October 2026 and 3 October 2026", false, true, true, false)]
    [InlineData(3, null, "written from 3 October 2026 on", false, false, true, true)]
    [InlineData(null, 3, "written up to 3 October 2026", true, true, true, false)]
    public void AskForARangeWithBothItsDays(
        int? first, int? second, string words, bool sept30, bool oct1, bool oct3, bool oct4)
    {
        var filter = AFilter();
        Choose(filter.Written, DayRange.Between);

        filter.Written.FirstDay = first is { } a ? new DateTime(2026, 10, a) : null;
        filter.Written.SecondDay = second is { } b ? new DateTime(2026, 10, b) : null;

        Assert.Equal($"Filter: {words}", filter.Description);
        Assert.Equal(
            [sept30, oct1, oct3, oct4],
            new[] { new DateOnly(2026, 9, 30), new(2026, 10, 1), new(2026, 10, 3), new(2026, 10, 4) }
                .Select(day => filter.Matches(AnEntry(on: day))));
    }

    [Fact]
    public void AskWhenTheWordsLastChanged()
    {
        var never = AnEntry(on: new DateOnly(2026, 1, 1));
        var edited = AnEntry(on: new DateOnly(2026, 1, 1));
        edited.Edit("Q", "New", Now);
        var filter = AFilter();

        Choose(filter.Edited, DayRange.Today);
        Assert.Equal((false, true), (filter.Matches(never), filter.Matches(edited)));

        Choose(filter.Edited, DayRange.Never);
        Assert.Equal((true, false), (filter.Matches(never), filter.Matches(edited)));
        Assert.Equal("Filter: never edited", filter.Description);
    }

    // Every entry was written on some day.
    [Fact]
    public void NotOfferNeverWritten() =>
        Assert.DoesNotContain(AFilter().Written.Choices, choice => choice.Range == DayRange.Never);

    [Fact]
    public void AskForAllKindsAtOnce()
    {
        var filter = AFilter("physics");
        Want(filter, "physics");
        Choose(filter.Written, DayRange.ThisWeek);
        filter.Words = "bragg";

        Assert.True(filter.Matches(AnEntry("Bragg", tags: ["physics"])));
        Assert.False(filter.Matches(AnEntry("Bragg")));
        Assert.False(filter.Matches(AnEntry("Debye", tags: ["physics"])));
        Assert.False(filter.Matches(
            AnEntry("Bragg", on: new DateOnly(2026, 9, 1), tags: ["physics"])));
        Assert.Equal("Filter: #physics, written this week, “bragg”", filter.Description);
    }

    [Fact]
    public void ClearEverythingInOneChange()
    {
        var filter = AFilter("physics", "lab");
        Want(filter, "physics");
        LeaveOut(filter, "lab");
        filter.Words = "bragg";
        Choose(filter.Written, DayRange.OneDay);
        filter.Written.FirstDay = new DateTime(2026, 10, 3);
        Choose(filter.Edited, DayRange.Never);
        _changes = 0;

        filter.Clear();

        Assert.False(filter.IsOn);
        Assert.Equal("", filter.Words);
        Assert.Null(filter.Written.FirstDay);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void OfferEveryTagOnceByName()
    {
        var filter = AFilter();

        filter.OfferTagsOf([AnEntry(tags: ["lab", "Physics"]), AnEntry(tags: ["physics", "exam"])]);

        Assert.Equal(["#exam", "#lab", "#Physics"], filter.Tags.Select(choice => choice.Name));
    }

    [Fact]
    public void KeepWhatIsAskedWhenTheTagsChange()
    {
        var filter = AFilter("physics", "lab");
        Want(filter, "physics");

        filter.OfferTagsOf([AnEntry(tags: "exam")]);

        // #lab is gone with its last entry. #physics is still asked about.
        Assert.Equal(["#exam", "#physics"], filter.Tags.Select(choice => choice.Name));
        Assert.Equal("Filter: #physics", filter.Description);
    }

    [Fact]
    public void KeepTheTagsInUseInSightWhileAnotherIsLookedFor()
    {
        var filter = AFilter("physics", "lab", "exam");
        LeaveOut(filter, "exam");

        filter.TagFinder.Words = "phy";
        Assert.Equal(["exam", "physics"], filter.TagFinder.Shown.Select(choice => choice.Tag.Name));

        filter.Clear();
        Assert.Equal(3, filter.TagFinder.Shown.Count);
    }

    [Fact]
    public void AskAllOrAnyOnlyAboutSeveralTags()
    {
        var filter = AFilter("physics", "lab");
        Want(filter, "physics");
        Assert.False(filter.WantsSeveralTags);

        Want(filter, "lab");

        Assert.True(filter.WantsSeveralTags);
    }
}
