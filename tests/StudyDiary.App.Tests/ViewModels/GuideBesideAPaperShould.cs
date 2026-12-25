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

public class GuideBesideAPaperShould : PaperTests
{
    private static readonly PageRect Figure = new(100, 100, 300, 250);

    private async Task<DiaryViewModel> AReadingDiary()
    {
        var store = new InMemoryEntryStore([], papers: [APaper("Edge transport", Edge, new PdfFile("one.pdf", "edge.pdf"))]);
        store.PaperFiles.Kept.Add("one.pdf");
        var diary = await ADiary(store);
        await diary.Papers.ReadPdfAsync();
        return diary;
    }

    private static void PickText(DiaryViewModel diary)
    {
        var page = new PageWriter().Line("The current lasts.", 50, 100).Read();
        diary.Reader!.PickText(3, page, page.ParagraphAt(0));
    }

    [Fact]
    public async Task SayThatWrongTextCanBeAPictureOnceTextIsPicked()
    {
        Guides.ShowsTips = true;
        var diary = await AReadingDiary();
        Assert.False(diary.Guide.IsShown);

        PickText(diary);
        Assert.Equal(
            new GuideLine(HelpTopic.KeepAPassageAsAPicture.How, GuideTarget.PassagePicture, "OK"), diary.Guide.Line);

        // Done is as good as read, and it is said once.
        diary.Reader!.Writing.UsePicture();
        Assert.False(diary.Guide.IsShown);
        diary.Reader.Writing.UseText();
        Assert.False(diary.Guide.IsShown);
    }

    [Fact]
    public async Task SayNothingOfItForAFigureWhichIsAPictureAlready()
    {
        Guides.ShowsTips = true;
        var diary = await AReadingDiary();

        diary.Reader!.PickArea(2, Figure);

        Assert.False(diary.Guide.IsShown);
        Assert.DoesNotContain("passage", Guides.SeenTips);
    }

    [Fact]
    public async Task SayItInTheChapterOnPapersOnceSomethingIsPicked()
    {
        var diary = await AReadingDiary();
        diary.Guide.Start(GuideChapter.All.Single(chapter => chapter.Key == "papers"));
        while (!diary.Guide.Line!.Text.StartsWith("Click a paragraph", StringComparison.Ordinal))
            diary.Guide.Next();

        PickText(diary);

        Assert.Equal(HelpTopic.KeepAPassageAsAPicture.How, diary.Guide.Line.Text);
        Assert.Equal(GuideTarget.PassagePicture, diary.Guide.Line.Target);
    }

    [Theory]
    [InlineData("wrong text")]
    [InlineData("formula paper")]
    [InlineData("image")]
    public void BeFoundInHelp(string words) => Assert.True(HelpTopic.KeepAPassageAsAPicture.Matches(words));
}
