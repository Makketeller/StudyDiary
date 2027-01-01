// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class OutfitDrawingShould
{
    [Fact]
    public void BeThereForEveryOutfitAndNoOther()
    {
        var outfits = Outfit.AnyTime.Concat(Outfit.ForADay).Where(outfit => outfit != Outfit.None).ToList();

        Assert.Equal(outfits.Select(outfit => outfit.Key).Order(), OutfitDrawing.All.Keys.Order());
        Assert.All(outfits, outfit => Assert.NotEmpty(OutfitDrawing.Of(outfit).Shapes));
        Assert.Empty(OutfitDrawing.Of(Outfit.None).Shapes);
    }

    [Fact]
    public void ThrowOnlyAHat() =>
        Assert.All(OutfitDrawing.All.Values.Where(outfit => outfit.IsThrown), outfit =>
            Assert.Contains(OutfitLayer.Hat, outfit.Shapes.Select(layer => layer.Key)));
}
