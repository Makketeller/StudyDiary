// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class GraphViewModelShould
{
    private Graph? _done;
    private bool _isCancelled;

    private GraphViewModel New() => new(graph => _done = graph, () => _isCancelled = true);

    private GraphViewModel Changing(Graph graph) => new(graph, changed => _done = changed, () => _isCancelled = true);

    [Fact]
    public void BeginEmpty()
    {
        var sheet = New();

        Assert.True(sheet.IsEmpty);
        Assert.False(sheet.CanFinish);
        Assert.False(sheet.CanAdd);
        Assert.Null(sheet.Plot);
        Assert.Null(sheet.Problem);
        Assert.Null(Assert.Single(sheet.Rows).Problem);
    }

    [Fact]
    public void DrawWhatIsWritten()
    {
        var sheet = New();
        sheet.Rows[0].Text = " x² ";
        sheet.Across = " time ";

        Assert.NotNull(sheet.Plot);
        sheet.Done();
        Assert.Equal(["x²"], _done!.Formulas);
        Assert.Equal(("-10", "10", "time", ""), (_done.From, _done.To, _done.Across, _done.Up));
    }

    [Fact]
    public void DrawTheOthersWhileOneIsWrong()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x²";
        sheet.AddCurve();
        sheet.Rows[1].Text = "x +";

        Assert.Equal("x²", Assert.Single(sheet.Plot!.Curves).Formula);
        Assert.Null(sheet.Rows[0].Problem);
        Assert.NotNull(sheet.Rows[1].Problem);
        Assert.False(sheet.CanFinish);
        sheet.Done();
        Assert.Null(_done);
    }

    // At every other key it would be gone and back.
    [Fact]
    public void KeepTheGraphWhileItsFormulaIsUnfinished()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x";
        var drawn = sheet.Plot;

        sheet.Rows[0].Text = "x+";
        Assert.Same(drawn, sheet.Plot);
        Assert.False(sheet.CanFinish);

        sheet.Rows[0].Text = "x+1";
        Assert.NotSame(drawn, sheet.Plot);

        sheet.Rows[0].Text = "";
        Assert.Null(sheet.Plot);
    }

    [Fact]
    public void LeaveOutALineWithNothingOnIt()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x";
        sheet.AddCurve();

        sheet.Done();

        Assert.Equal(["x"], _done!.Formulas);
    }

    [Fact]
    public void HaveThreeCurvesAtMost()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x";
        foreach (var formula in new[] { "x²", "x³" })
        {
            Assert.True(sheet.CanAdd);
            sheet.AddCurve();
            sheet.Rows[^1].Text = formula;
        }

        Assert.False(sheet.CanAdd);
        sheet.AddCurve();
        Assert.Equal([0, 1, 2], sheet.Rows.Select(row => row.Number));
    }

    [Fact]
    public void KeepOneLineWhenCurvesAreRemoved()
    {
        var sheet = New();
        Assert.False(sheet.Rows[0].CanBeRemoved);
        sheet.Rows[0].Text = "x";
        sheet.AddCurve();
        sheet.Rows[1].Text = "x²";
        Assert.True(sheet.Rows[0].CanBeRemoved);

        sheet.Remove(sheet.Rows[0]);
        sheet.Remove(sheet.Rows[0]);

        var left = Assert.Single(sheet.Rows);
        Assert.Equal(("x²", 0, false), (left.Text, left.Number, left.CanBeRemoved));
    }

    [Fact]
    public void SayWhatIsWrongWithWhereXBegins()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x";
        sheet.From = "ten";

        Assert.Equal("Where x begins and ends has to be a number.", sheet.Problem);
        Assert.False(sheet.CanFinish);

        sheet.From = "0";
        Assert.Null(sheet.Problem);
        Assert.True(sheet.CanFinish);
    }

    [Fact]
    public void DrawEveryReadyMadeGraph()
    {
        foreach (var start in GraphStart.All)
        {
            var sheet = New();
            sheet.StartWith(start);

            Assert.True(sheet.CanFinish, start.Name);
            Assert.Equal((start.From, start.To), (sheet.From, sheet.To));
        }
    }

    [Fact]
    public void WriteOnlyWhatIsReadWithItsButtons()
    {
        foreach (var key in GraphKey.All)
            Assert.Null(GraphFormula.Read(key.After == "" ? key.Before : key.Before + "x" + key.After).Problem);
    }

    [Fact]
    public void ShowTheGraphThatIsChanged()
    {
        var graph = new Graph(["x", "x²"], "0", "2π", "t", "U");
        var sheet = Changing(graph);

        Assert.Equal(["x", "x²"], sheet.Rows.Select(row => row.Text));
        Assert.Equal(2, sheet.Plot!.Curves.Length);
        sheet.Done();
        Assert.Equal(graph.Formulas, _done!.Formulas);
        Assert.Equal(graph with { Formulas = _done.Formulas }, _done);
    }

    [Fact]
    public void StartOver()
    {
        var sheet = Changing(new(["x", "x²"], "0", "1", "t", "U"));

        sheet.Clear();

        Assert.True(sheet.IsEmpty);
        Assert.Single(sheet.Rows);
        Assert.Equal(("-10", "10", "", ""), (sheet.From, sheet.To, sheet.Across, sheet.Up));
    }

    [Fact]
    public void BeCancelled()
    {
        New().Cancel();

        Assert.True(_isCancelled);
        Assert.Null(_done);
    }

    [Fact]
    public async Task BePutWhereTheViewSays()
    {
        var (writing, written) = (await AWritingSheet(), "");

        writing.StartGraph(words => written = words);
        Assert.True(writing.IsCoveredBySheet);
        writing.Graph!.Rows[0].Text = "x²";
        writing.Graph.Done();

        Assert.Equal("![Graph of x²](<graph:y=x²;from=-10;to=10>)", written);
        Assert.False(writing.IsCoveredBySheet);

        writing.StartGraph(_ => Assert.Fail("Nothing is written when it is cancelled."));
        writing.Graph!.Cancel();
        Assert.Null(writing.Graph);
    }

    [Fact]
    public async Task TakeThePlaceOfTheOldOne()
    {
        var writing = await AWritingSheet();
        writing.Title = "Is ![Graph of x²](<graph:y=x²;from=-10;to=10>) even?";
        writing.Body = "Not ![Graph of x](<graph:y=x>)";

        writing.ChangeGraph(new GraphPart("y=x²;from=-10;to=10", "Graph of x²"));
        writing.Graph!.To = "3";
        writing.Graph.Done();

        Assert.Equal("Is ![Graph of x²](<graph:y=x²;from=-10;to=3>) even?", writing.Title);
        Assert.Equal("Not ![Graph of x](<graph:y=x>)", writing.Body);
    }

    private static async Task<WritingViewModel> AWritingSheet()
    {
        var clock = new ManualTimeProvider(new(2026, 12, 24, 9, 0, 0, TimeSpan.FromHours(1)));
        var diary = await DiaryViewModel.LoadAsync(
            new InMemoryEntryStore([]), clock, new LeitnerScheduler(), LeitnerLadder.Default, new Random(1),
            new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());
        diary.StartNewEntry();
        return diary.Writing!;
    }
}
