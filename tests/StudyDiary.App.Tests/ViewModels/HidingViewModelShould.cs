// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class HidingViewModelShould
{
    private static readonly HiddenPart Label = new(10, 10, 20, 10);

    private ImmutableArray<HiddenPart>? _result;
    private bool _isCancelled;

    private HidingViewModel AHiding(params HiddenPart[] parts) =>
        new("plot.png", () => null, [.. parts], done: hidden => _result = hidden, cancelled: () => _isCancelled = true);

    // Corners are grabbed from one percent away.
    private static void Drag(HidingViewModel hiding, (double X, double Y) from, params (double X, double Y)[] to)
    {
        hiding.Press(from.X, from.Y, reachX: 1, reachY: 1);
        foreach (var (x, y) in to)
            hiding.DragTo(x, y);
        hiding.Release();
    }

    [Fact]
    public void AddOneBoxForOneDrag()
    {
        var hiding = AHiding();

        Drag(hiding, (10, 10), (15, 12), (30, 20));

        Assert.Equal([Label], hiding.Parts);
        Assert.Equal(0, hiding.Selected);
    }

    [Fact]
    public void AddNothingForAClick()
    {
        var hiding = AHiding();

        Drag(hiding, (10, 10), (10.1, 10.1));

        Assert.Empty(hiding.Parts);
    }

    [Fact]
    public void MoveTheBoxThatIsDragged()
    {
        var hiding = AHiding(Label);

        Drag(hiding, (15, 15), (45, 35));

        Assert.Equal([Label with { Left = 40, Top = 30 }], hiding.Parts);
    }

    [Fact]
    public void PullACornerOfTheSelectedBox()
    {
        var hiding = AHiding(Label);
        Drag(hiding, (15, 15));

        Drag(hiding, (30.5, 20.5), (50, 40));

        Assert.Equal([new HiddenPart(10, 10, 40, 30)], hiding.Parts);
    }

    [Fact]
    public void KeepABoxLargeEnoughToTakeHoldOf()
    {
        var hiding = AHiding(Label);
        Drag(hiding, (15, 15));

        Drag(hiding, (30, 20), (12, 12), (10, 10));

        Assert.Equal([new HiddenPart(10, 10, 2, 2)], hiding.Parts);
    }

    [Fact]
    public void DoNothingWhenTheMouseOnlyPasses()
    {
        var hiding = AHiding(Label);

        hiding.DragTo(50, 50);

        Assert.Equal([Label], hiding.Parts);
        Assert.Null(hiding.Selected);
    }

    [Fact]
    public void RemoveOnlyTheSelectedBox()
    {
        var other = Label with { Left = 60 };
        var hiding = AHiding(Label, other);
        hiding.DeleteSelected();
        Assert.Equal(2, hiding.Parts.Length);
        Drag(hiding, (15, 15));

        hiding.DeleteSelected();

        Assert.Equal([other], hiding.Parts);
        Assert.False(hiding.HasSelected);
    }

    [Fact]
    public void UndoOneStepAtATime()
    {
        var hiding = AHiding(Label);
        Drag(hiding, (15, 15), (45, 35));
        hiding.DeleteSelected();

        hiding.Undo();
        Assert.Equal([Label with { Left = 40, Top = 30 }], hiding.Parts);
        hiding.Undo();
        Assert.Equal([Label], hiding.Parts);
        hiding.Undo();
        Assert.Equal([Label], hiding.Parts);
    }

    [Fact]
    public void GiveTheBoxesOnlyWhenDone()
    {
        var hiding = AHiding();
        Drag(hiding, (10, 10), (30, 20));
        Assert.Null(_result);

        hiding.Done();

        Assert.Equal([Label], _result!.Value);
        Assert.False(_isCancelled);
    }

    [Fact]
    public void GiveNothingWhenCancelled()
    {
        var hiding = AHiding();
        Drag(hiding, (10, 10), (30, 20));

        hiding.Cancel();

        Assert.Null(_result);
        Assert.True(_isCancelled);
    }
}
