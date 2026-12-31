// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.Tests.ViewModels;

public class TagFinderShould
{
    private readonly TagFinder _finder = new();

    [Theory]
    [InlineData("", 4)]
    [InlineData("  ", 4)]
    [InlineData("#", 4)]
    [InlineData("opt", 2)]
    [InlineData("#OPT", 2)]
    [InlineData("january", 1)]
    [InlineData("atomos", 1)]
    [InlineData("zebra", 0)]
    public void ShowTheTagsWithWhatIsTypedInTheirName(string words, int shown)
    {
        Offer("átomos", "exam-january", "fiber-optics", "optics");

        _finder.Words = words;

        Assert.Equal(shown, _finder.Shown.Count);
        Assert.Equal(shown == 0, _finder.FoundNothing);
    }

    [Fact]
    public void PressTheOneThatBeginsSoFirst()
    {
        var tags = Offer("fiber-optics", "optics");
        _finder.Words = "opt";

        _finder.TurnTheFirst();

        Assert.Equal([false, true], tags.Select(tag => tag.IsChosen));
        Assert.Equal("", _finder.Words);
    }

    [Fact]
    public void PressNothingWhenNothingIsTypedOrFound()
    {
        var tags = Offer("optics");

        _finder.TurnTheFirst();
        _finder.Words = "zebra";
        _finder.TurnTheFirst();

        Assert.False(tags[0].IsChosen);
        Assert.Equal("zebra", _finder.Words);
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(9, true)]
    public void BeThereOnlyForManyTags(int tags, bool expected)
    {
        Offer([.. Enumerable.Range(1, tags).Select(i => $"tag{i}")]);

        Assert.Equal(expected, _finder.IsNeeded);
    }

    private PracticeTag[] Offer(params string[] names)
    {
        PracticeTag[] tags = [.. names.Select(name => new PracticeTag(new Tag(name), turned: () => { }))];
        _finder.Offer(tags);
        return tags;
    }
}
