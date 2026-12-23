// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.Tests.ViewModels;

public class MissingPdfsShould : PaperTests
{
    private readonly FakePaperFiles _files = new();

    [Fact]
    public void SayNothingWhenEveryPdfIsThere()
    {
        _files.Kept.Add("one.pdf");

        Assert.Null(MissingPdfs.Notice(
            [APaper("Here", pdf: new PdfFile("one.pdf", "here.pdf")), APaper("Never had one")], _files));
    }

    [Fact]
    public void NameThePapersThatLostTheirPdf()
    {
        var notice = MissingPdfs.Notice(
            [APaper("Edge transport in thin films", Edge, new PdfFile("one.pdf", "edge.pdf"))], _files);

        Assert.Contains("Author 2024, Edge transport in thin films", notice);
    }

    [Fact]
    public void NameOnlyAFewOfMany()
    {
        var papers = Enumerable.Range(1, 8)
            .Select(number => APaper($"Paper {number}", pdf: new PdfFile($"{number}.pdf", "a.pdf")));

        var notice = MissingPdfs.Notice(papers, _files);

        Assert.Contains("Paper 5; and 3 more", notice);
        Assert.DoesNotContain("Paper 6", notice);
    }
}
