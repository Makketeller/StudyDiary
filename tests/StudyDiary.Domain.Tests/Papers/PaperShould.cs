// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Papers;

namespace StudyDiary.Domain.Tests.Papers;

public class PaperShould
{
    private const string BibTeX = "@article{k, title={Edge transport}, author={Author, A. and Author, B.}, year={2024}}";

    private static readonly DateTimeOffset AddedAt = new(2026, 12, 22, 14, 30, 0, TimeSpan.FromHours(1));

    private static Paper APaper(string title = "Edge transport", string? bibTeX = BibTeX) =>
        Paper.Create(title, bibTeX, new PdfFile("a3f2c9d1b07e.pdf", "edge.pdf"), AddedAt);

    [Fact]
    public void PreserveTheValuesItIsGiven()
    {
        var paper = APaper();

        Assert.NotEqual(Guid.Empty, paper.Id);
        Assert.Equal("Edge transport", paper.Title);
        Assert.Equal(BibTeX, paper.BibTeX);
        Assert.Equal(new PdfFile("a3f2c9d1b07e.pdf", "edge.pdf"), paper.Pdf);
        Assert.Equal(AddedAt, paper.AddedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void NeedATitle(string title)
    {
        Assert.Throws<ArgumentException>(() => APaper(title));
        Assert.Throws<ArgumentException>(() => APaper().Edit(title, null, null));
    }

    [Fact]
    public void RejectAnEmptyId() =>
        Assert.Throws<ArgumentException>(() => new Paper(Guid.Empty, "T", null, null, AddedAt));

    [Fact]
    public void GoByItsFirstAuthorAndYear()
    {
        Assert.Equal("Author 2024", APaper().ShortName);
        Assert.Equal("Author 2024, Edge transport", APaper().FullName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no reference at all")]
    [InlineData("@article{k, year = 2024}")]
    public void GoByItsTitleWithoutAnAuthor(string? bibTeX)
    {
        Assert.Equal("Edge transport", APaper(bibTeX: bibTeX).ShortName);
        Assert.Equal("Edge transport", APaper(bibTeX: bibTeX).FullName);
    }

    [Fact]
    public void LeaveOutAYearItDoesNotKnow() =>
        Assert.Equal("Author", APaper(bibTeX: "@misc{k, author = {A. Author}}").ShortName);

    [Fact]
    public void ReadItsNewBibTeXWhenEdited()
    {
        var paper = APaper();

        paper.Edit("New title", "@article{k, author={B. Other}, year=2025}", pdf: null);

        Assert.Equal("Other 2025, New title", paper.FullName);
        Assert.Null(paper.Pdf);
    }
}
