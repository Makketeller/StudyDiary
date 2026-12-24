// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Domain.Tests.Entries;

public class SourceShould
{
    private static readonly Guid Paper = Guid.NewGuid();

    [Fact]
    public void KeepEverythingButTheLinkOnceItsPaperIsDeleted() =>
        Assert.Equal(
            Source.FromDeleted("Author 2024, Edge transport", page: 3, isAnswer: true),
            Source.From(Paper, page: 3, isAnswer: true).WithoutLink("Author 2024, Edge transport"));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectAPageBeforeTheFirst(int page) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Source.From(Paper, page));

    [Fact]
    public void RejectAPaperWithoutAnIdOrAName()
    {
        Assert.Throws<ArgumentException>(() => Source.From(Guid.Empty));
        Assert.Throws<ArgumentException>(() => Source.FromDeleted(" "));
    }

    [Fact]
    public void BeEqualToOneThatSaysTheSame()
    {
        Assert.Equal(Source.From(Paper, 3), Source.From(Paper, 3));
        Assert.NotEqual(Source.From(Paper, 3), Source.From(Paper, 4));
    }
}
