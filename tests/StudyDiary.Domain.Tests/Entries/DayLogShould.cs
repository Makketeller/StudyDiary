// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Domain.Tests.Entries;

public class DayLogShould
{
    private static readonly DateOnly Day = new(2026, 12, 22);
    private static readonly DateTimeOffset Moment =
        new(2026, 12, 23, 0, 5, 0, TimeSpan.FromHours(1));

    [Fact]
    public void PreserveEverythingGivenToTheConstructor()
    {
        var id = Guid.NewGuid();
        var modifiedAt = Moment.AddDays(1);

        var post = new DayLog(id, "Aligned the laser.", Day, Moment, modifiedAt);

        Assert.Equal(id, post.Id);
        Assert.Equal("Aligned the laser.", post.Body);
        Assert.Equal(Day, post.CreatedOn);
        Assert.Equal(Moment, post.CreatedAt);
        Assert.Equal(modifiedAt, post.ModifiedAt);
    }

    [Fact]
    public void StartWithAnIdOfItsOwnAndNeverEdited()
    {
        var first = DayLog.Create("Same words", Day, Moment);
        var second = DayLog.Create("Same words", Day, Moment);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Null(first.ModifiedAt);
    }

    [Fact]
    public void RefuseAnEmptyId() =>
        Assert.Throws<ArgumentException>(
            () => new DayLog(Guid.Empty, "Words", Day, Moment, modifiedAt: null));

    [Theory]
    [InlineData("")]
    [InlineData(" \n\t")]
    public void RefuseABlankBody(string body)
    {
        var post = DayLog.Create("Words", Day, Moment);

        Assert.Throws<ArgumentException>(() => DayLog.Create(body, Day, Moment));
        Assert.Throws<ArgumentException>(() => post.Edit(body, Moment));
        Assert.Equal("Words", post.Body);
    }

    [Fact]
    public void KeepItsDayWhenItIsEdited()
    {
        var post = DayLog.Create("Words", Day, Moment);

        post.Edit("Other words", Moment.AddDays(3));

        Assert.Equal("Other words", post.Body);
        Assert.Equal(Moment.AddDays(3), post.ModifiedAt);
        Assert.Equal(Day, post.CreatedOn);
        Assert.Equal(Moment, post.CreatedAt);
    }
}
