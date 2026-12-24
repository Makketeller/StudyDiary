// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The sheet for a graph (DESIGN §9): its formulas, the part of x to show and
/// the names of the axes, drawn while they are typed. Made by a writing sheet,
/// which learns of the graph only when the user is done.
/// </summary>
public sealed class GraphViewModel : ViewModelBase
{
    private const string FirstFrom = "-10", FirstTo = "10";

    private readonly Action<Graph> _done;
    private readonly Action _cancelled;

    private string _from = FirstFrom;
    private string _to = FirstTo;
    private string _across = "";
    private string _up = "";
    private GraphPlot? _plot;
    private string? _problem;

    /// <param name="done">Gets the graph once the user is done with it.</param>
    internal GraphViewModel(Action<Graph> done, Action cancelled)
    {
        _done = done;
        _cancelled = cancelled;
        Rows = [new GraphRow(this, "")];
    }

    /// <summary>The same to change one that is in the entry already.</summary>
    internal GraphViewModel(Graph graph, Action<Graph> done, Action cancelled)
        : this(done, cancelled)
    {
        (_from, _to, _across, _up) = (graph.From, graph.To, graph.Across, graph.Up);
        if (graph.Formulas.Length > 0)
            Rows = [.. graph.Formulas.Select(formula => new GraphRow(this, formula))];
        Draw();
    }

    /// <summary>The formulas, one on each line.</summary>
    public ObservableCollection<GraphRow> Rows { get; }

    public string From
    {
        get => _from;
        set => Set(ref _from, value);
    }

    public string To
    {
        get => _to;
        set => Set(ref _to, value);
    }

    /// <summary>The name of the axis across, or nothing.</summary>
    public string Across
    {
        get => _across;
        set => Set(ref _across, value);
    }

    /// <summary>The name of the axis going up, or nothing.</summary>
    public string Up
    {
        get => _up;
        set => Set(ref _up, value);
    }

    private void Set(ref string field, string? value, [CallerMemberName] string name = "")
    {
        if (SetField(ref field, value ?? "", name))
            Draw();
    }

    // What it looks like

    /// <summary>What to draw of the formulas that can be, or the last that could, or null for nothing yet.</summary>
    public GraphPlot? Plot
    {
        get => _plot;
        private set => SetField(ref _plot, value);
    }

    /// <summary>What is wrong with more than one formula, such as where x begins, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    public bool IsEmpty => Rows.All(row => row.IsBlank);

    public bool CanAdd => Rows.Count < Graph.MostCurves && !Rows[^1].IsBlank;

    /// <summary>One that would lose a formula on the way to the entry is not done yet.</summary>
    public bool CanFinish => !IsEmpty && Problem is null && Rows.All(row => row.Problem is null);

    // Each formula is drawn or says why not, whatever the others do.
    internal void Draw()
    {
        var number = 0;
        foreach (var row in Rows)
        {
            row.Problem = row.IsBlank ? null : GraphFormula.Read(row.Text).Problem;
            row.CanBeRemoved = Rows.Count > 1;
            row.Number = row.IsBlank || row.Problem is not null ? Math.Min(number, Graph.MostCurves - 1) : number++;
        }

        string? problem = null;
        var plot = number == 0 ? null : GraphPlot.Of(Drawn(), out problem);
        Problem = problem;
        // A formula is unfinished at every other key. The graph stays meanwhile,
        // or it would blink.
        if (plot is not null || IsEmpty)
            Plot = plot;
        foreach (var name in new[] { nameof(IsEmpty), nameof(CanAdd), nameof(CanFinish) })
            OnPropertyChanged(name);
    }

    private Graph Drawn() => new(
        [.. Rows.Where(row => !row.IsBlank && row.Problem is null).Select(row => row.Text.Trim())],
        From.Trim(), To.Trim(), Across.Trim(), Up.Trim());

    // Steps

    /// <summary>The curves people draw most, to begin with.</summary>
    public IReadOnlyList<GraphStart> Starts => GraphStart.All;

    public void StartWith(GraphStart start)
    {
        ArgumentNullException.ThrowIfNull(start);

        // All at once, so that nothing is drawn halfway.
        (_from, _to) = (start.From, start.To);
        OnPropertyChanged(nameof(From));
        OnPropertyChanged(nameof(To));
        Rows[0].Text = start.Formula;
    }

    public void AddCurve()
    {
        if (!CanAdd)
            return;

        Rows.Add(new GraphRow(this, ""));
        Draw();
    }

    public void Remove(GraphRow row)
    {
        if (Rows.Count > 1 && Rows.Remove(row))
            Draw();
    }

    public void Clear()
    {
        (_from, _to, _across, _up) = (FirstFrom, FirstTo, "", "");
        Rows.Clear();
        Rows.Add(new GraphRow(this, ""));
        foreach (var name in new[] { nameof(From), nameof(To), nameof(Across), nameof(Up) })
            OnPropertyChanged(name);
        Draw();
    }

    // Done

    public void Done()
    {
        if (CanFinish)
            _done(Drawn());
    }

    public void Cancel() => _cancelled();
}

/// <summary>One formula being written.</summary>
public sealed class GraphRow : ViewModelBase
{
    private readonly GraphViewModel _sheet;
    private string _text;
    private string? _problem;
    private int _number;
    private bool _canBeRemoved;

    internal GraphRow(GraphViewModel sheet, string text)
    {
        _sheet = sheet;
        _text = text;
    }

    public string Text
    {
        get => _text;
        set
        {
            if (SetField(ref _text, value ?? ""))
                _sheet.Draw();
        }
    }

    public bool IsBlank => string.IsNullOrWhiteSpace(Text);

    /// <summary>Why it can't be drawn, or null.</summary>
    public string? Problem
    {
        get => _problem;
        internal set => SetField(ref _problem, value);
    }

    /// <summary>Which curve of the graph it is, from 0. Its colour goes by it.</summary>
    public int Number
    {
        get => _number;
        internal set => SetField(ref _number, value);
    }

    public bool CanBeRemoved
    {
        get => _canBeRemoved;
        internal set => SetField(ref _canBeRemoved, value);
    }
}

/// <summary>A ready-made graph.</summary>
public sealed record GraphStart(string Name, string Formula, string From, string To)
{
    public static IReadOnlyList<GraphStart> All { get; } =
    [
        new("Sine wave", "sin(x)", "-10", "10"),
        new("Bell curve", "exp(-x²)", "-3", "3"),
        new("Single slit", "sin(x)/x", "-15", "15"),
        new("Decay", "exp(-x)", "0", "5"),
        new("Resonance", "1/(1+x²)", "-6", "6"),
        new("Parabola", "x²", "-3", "3"),
    ];
}

/// <summary>A button that writes a part of a formula, for whoever does not know how it is typed.</summary>
/// <param name="Before">What it writes before what is selected.</param>
/// <param name="After">What it writes after it. The cursor goes between the two.</param>
public sealed record GraphKey(string Text, string Name, string Before, string After = "")
{
    public static IReadOnlyList<GraphKey> All { get; } =
    [
        new("x²", "x squared", "x²"),
        new("√", "Square root", "√(", ")"),
        new("eˣ", "Exponential", "exp(", ")"),
        new("ln", "Natural logarithm", "ln(", ")"),
        new("log", "Logarithm with base 10", "log(", ")"),
        new("sin", "Sine", "sin(", ")"),
        new("cos", "Cosine", "cos(", ")"),
        new("tan", "Tangent", "tan(", ")"),
        new("π", "Pi", "π"),
        new("|x|", "Without its sign", "|", "|"),
    ];
}
