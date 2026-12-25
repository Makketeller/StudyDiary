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

    private GraphViewModel New(GraphKind kind) => Changing(GraphKindFacts.Of(kind).Fresh);

    private static System.Collections.Immutable.ImmutableArray<GraphCurve> Curves(GraphViewModel sheet) =>
        Assert.IsType<PlanePlot>(sheet.Plot).Curves;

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

        Assert.Equal("x²", Assert.Single(Curves(sheet)).Formula);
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

    [Theory]
    [MemberData(nameof(Kinds))]
    public void DrawEveryReadyMadeGraph(GraphKind kind)
    {
        foreach (var start in GraphKindFacts.Of(kind).Starts)
        {
            var sheet = New(kind);
            sheet.StartWith(start);

            Assert.True(sheet.CanFinish, start.Name);
            sheet.Done();
            Assert.Equal(kind, _done!.Kind);
            Assert.Equal(start.Graph.Formulas, _done.Formulas);
            Assert.Equal(start.Graph.Letters, _done.Letters);
            Assert.Equal((start.Graph.From, start.Graph.To, start.Graph.FromY, start.Graph.ToY), (_done.From, _done.To, _done.FromY, _done.ToY));
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void WriteOnlyWhatIsReadWithItsButtons(GraphKind kind)
    {
        var facts = GraphKindFacts.Of(kind);
        foreach (var key in facts.Buttons)
            Assert.Null(GraphFormula.Read(key.After == "" ? key.Before : key.Before + facts.First + key.After, facts.Variables).Problem);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ShowAnExampleThatCanBeDrawn(GraphKind kind)
    {
        var sheet = New(kind);
        foreach (var row in sheet.Rows)
            row.Text = row.Hint;

        Assert.True(sheet.CanFinish);
        Assert.True(sheet.Plot!.IsOf(kind));
    }

    public static TheoryData<GraphKind> Kinds() => [.. Enum.GetValues<GraphKind>().Where(kind => kind != GraphKind.Unknown)];

    // Logarithmic axes

    [Theory]
    [InlineData("-10", "10", "0.01")]
    [InlineData("0", "10", "0.01")]
    [InlineData("0", "50000", "10")]
    [InlineData("-1", "2π", "0.001")]
    public void MoveTheStartAboveZeroForALogarithmicAxisAndBackAgain(string from, string to, string moved)
    {
        var sheet = New();
        sheet.Rows[0].Text = "x²";
        (sheet.From, sheet.To) = (from, to);

        sheet.IsLogAcross = true;
        Assert.Equal((moved, null), (sheet.From, sheet.Problem));
        Assert.True(sheet.CanFinish);

        sheet.IsLogAcross = false;
        Assert.Equal(from, sheet.From);
    }

    [Fact]
    public void LeaveAStartThatFitsOrWasTypedSince()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x²";
        sheet.From = "2";
        sheet.IsLogAcross = true;
        Assert.Equal("2", sheet.From);

        sheet.IsLogAcross = false;
        sheet.From = "-10";
        sheet.IsLogAcross = true;
        sheet.From = "0.5";
        sheet.IsLogAcross = false;
        Assert.Equal("0.5", sheet.From);
    }

    [Fact]
    public void SayWhyALogarithmicAxisCanShowNothingBelowZero()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x²";
        sheet.To = "-1";
        sheet.IsLogAcross = true;

        Assert.Equal("-10", sheet.From);
        Assert.NotNull(sheet.Problem);
    }

    // From one kind to another

    [Fact]
    public void LeaveEachKindAsItWas()
    {
        var sheet = New();
        sheet.Rows[0].Text = "x²";
        sheet.To = "3";
        sheet.IsLogUp = true;

        sheet.IsPolar = true;
        Assert.True(sheet.IsEmpty);
        Assert.False(sheet.IsCurve);
        Assert.Null(sheet.Plot);
        Assert.Equal(("0", "2π"), (sheet.From, sheet.To));
        sheet.Rows[0].Text = "cos(θ)";

        sheet.IsCurve = true;
        Assert.Equal(("x²", "3", true), (sheet.Rows[0].Text, sheet.To, sheet.IsLogUp));
        Assert.IsType<PlanePlot>(sheet.Plot);
        sheet.IsPolar = true;
        Assert.Equal("cos(θ)", sheet.Rows[0].Text);
    }

    [Fact]
    public void ShowOneFormulaAsAMapAndAsASurface()
    {
        var sheet = New(GraphKind.Map);
        sheet.Rows[0].Text = "x y";
        sheet.FromY = "-1";

        sheet.IsSurface = true;

        Assert.Equal(("x y", "-1"), (sheet.Rows[0].Text, sheet.FromY));
        Assert.True(((FieldPlot)sheet.Plot!).IsSurface);
        sheet.Done();
        Assert.Equal(GraphKind.Surface, _done!.Kind);
    }

    // A button that goes out says so too, and that chooses nothing.
    [Fact]
    public void StayWhenAButtonGoesOut()
    {
        var sheet = New(GraphKind.Map);

        sheet.IsMap = false;
        sheet.IsCurve = false;

        Assert.True(sheet.IsMap);
    }

    [Fact]
    public void WaitForBothFormulasOfAPair()
    {
        var sheet = New(GraphKind.Path);
        Assert.Equal(["x", "y"], sheet.Rows.Select(row => row.Label));
        sheet.Rows[0].Text = "cos(t)";

        Assert.True(sheet.NeedsAnother);
        Assert.False(sheet.CanFinish || sheet.CanAdd || sheet.Rows[0].CanBeRemoved);
        Assert.Null(sheet.Plot);
        Assert.Null(sheet.Problem);

        sheet.Rows[1].Text = "sin(t)";
        Assert.True(sheet.CanFinish);
    }

    // Letters

    [Fact]
    public void HaveASliderForEachLetter()
    {
        var sheet = New();
        sheet.Rows[0].Text = "a sin(k x)";

        Assert.Equal("ak", string.Concat(sheet.Sliders.Select(slider => slider.Letter)));
        Assert.All(sheet.Sliders, slider => Assert.Equal((1, 0, 5), (slider.Number, slider.Least, slider.Most)));

        sheet.Sliders[0].Number = 2.5;
        Assert.Equal("2.5", sheet.Sliders[0].Text);
        Assert.InRange(((PlanePlot)sheet.Plot!).Top, 2.5, 3);
        sheet.Done();
        Assert.Equal([new('a', "2.5"), new('k', "1")], _done!.Letters);
    }

    [Fact]
    public void KeepASliderWhileItsFormulaIsUnfinished()
    {
        var sheet = New();
        sheet.Rows[0].Text = "exp(-a x)";
        var slider = sheet.Sliders[0];
        slider.Text = "3";

        foreach (var text in new[] { "exp(-a x) +", "exp(-a x) + si", "exp(-a x) + sin(x)" })
        {
            sheet.Rows[0].Text = text;
            Assert.Same(slider, Assert.Single(sheet.Sliders));
        }

        sheet.Rows[0].Text = "x";
        Assert.False(sheet.HasSliders);
        sheet.Rows[0].Text = "a x";
        Assert.Equal("3", sheet.Sliders[0].Text);
    }

    [Theory]
    [InlineData("0.3", 0, 5)]
    [InlineData("-2", -5, 5)]
    [InlineData("40", 0, 80)]
    [InlineData("0.001", 0, 0.002)]
    [InlineData("0", 0, 5)]
    [InlineData("2π", 0, 4 * Math.PI)]
    public void ReachTheNumberThatIsTyped(string text, double least, double most)
    {
        var sheet = New();
        sheet.Rows[0].Text = "a x";
        sheet.Sliders[0].Text = text;

        Assert.Equal((least, most), (sheet.Sliders[0].Least, sheet.Sliders[0].Most));
        Assert.True(sheet.CanFinish);
    }

    // The slider hands back the number it was given.
    [Fact]
    public void KeepATypedNumberThatIsFinerThanTheSlider()
    {
        var sheet = New();
        sheet.Rows[0].Text = "a x";
        var slider = sheet.Sliders[0];
        slider.Text = "3.15";
        slider.Number = 3.15;
        Assert.Equal("3.15", slider.Text);

        slider.Text = "2π/7";
        slider.Number = slider.Number;
        Assert.Equal("2π/7", slider.Text);
    }

    [Fact]
    public void SayWhenALetterHasNoNumber()
    {
        var sheet = New();
        sheet.Rows[0].Text = "a x";
        sheet.Sliders[0].Text = "";

        Assert.Equal("“a” has to be a number.", sheet.Problem);
        Assert.False(sheet.CanFinish);
    }

    // Turning

    [Fact]
    public void KeepFromWhereASurfaceIsSeen()
    {
        var sheet = New(GraphKind.Surface);
        sheet.Rows[0].Text = "x y";
        Assert.False(sheet.IsTurned);

        sheet.Turn = 359.8;
        sheet.Tilt = 44.6;
        Assert.True(sheet.IsTurned);
        sheet.Done();
        Assert.Equal((0, 45), (_done!.Turn, _done.Tilt));

        sheet.TurnBack();
        Assert.False(sheet.IsTurned);
    }

    [Fact]
    public void ShowTheGraphThatIsChanged()
    {
        var graph = new Graph(["x", "x²"], "0", "2π", "t", "U");
        var sheet = Changing(graph);

        Assert.Equal(["x", "x²"], sheet.Rows.Select(row => row.Text));
        Assert.Equal(2, Curves(sheet).Length);
        sheet.Done();
        Assert.Equal(graph.Formulas, _done!.Formulas);
        Assert.Equal(graph with { Formulas = _done.Formulas }, _done);
    }

    [Fact]
    public void StartOver()
    {
        var sheet = Changing(new(["x", "a x²"], "0", "1", "t", "U") { Letters = [new('a', "2")], IsLogUp = true });

        sheet.Clear();

        Assert.False(sheet.HasSliders || sheet.IsLogUp);
        sheet.Rows[0].Text = "a";
        Assert.Equal("1", sheet.Sliders[0].Text);
        sheet.Rows[0].Text = "";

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
