// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PageRectShould
{
    [Fact]
    public void BeTheSameFromWhicheverCornerItIsDrawn()
    {
        var box = new PageRect(10, 20, 30, 50);

        Assert.Equal(box, PageRect.Between(new(10, 20), new(30, 50)));
        Assert.Equal(box, PageRect.Between(new(30, 20), new(10, 50)));
        Assert.Equal(box, PageRect.Between(new(30, 50), new(10, 20)));
    }

    [Fact]
    public void StayOnThePage()
    {
        var page = new PageSize(600, 800);

        Assert.Equal(new PageRect(0, 0, 600, 800), new PageRect(-5, -5, 700, 900).Within(page));
        Assert.Equal(new PageRect(10, 20, 30, 50), new PageRect(10, 20, 30, 50).Within(page));
    }
}
