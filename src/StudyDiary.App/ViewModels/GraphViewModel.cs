// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The sheet for a graph (DESIGN §9): what kind it is, its formulas, the part
/// to show and the names of the axes, drawn while they are typed. Made by a
/// writing sheet, which learns of the graph only when the user is done.
/// </summary>
public sealed class GraphViewModel : ViewModelBase
{
    private readonly Action<Graph> _done;
    private readonly Action _cancelled;

    // What each kind was left with, for when the user comes back to it.
    private readonly Dictionary<GraphKind, Graph> _left = [];

    // Letters keep their value while the sheet is open, also when a formula
    // loses one for a while.
    private readonly Dictionary<char, GraphSlider> _sliders = [];

    private GraphKind _kind;
    private string _from = "";
    private string _to = "";
    private string _fromY = "";
    private string _toY = "";
    private string _across = "";
    private string _up = "";
    private string _third = "";
    private bool _isLogAcross;
    private (string Before, string After)? _movedFrom;
    private bool _isLogUp;
    private bool _hasContours = true;
    private double _turn = Graph.FirstTurn;
    private double _tilt = Graph.FirstTilt;
    private GraphPlot? _plot;
    private string? _problem;

    /// <param name="done">Gets the graph once the user is done with it.</param>
    internal GraphViewModel(Action<Graph> done, Action cancelled)
        : this(GraphKindFacts.Of(GraphKind.Curve).Fresh, done, cancelled)
    {
    }

    /// <summary>The same to change one that is in the entry already.</summary>
    internal GraphViewModel(Graph graph, Action<Graph> done, Action cancelled)
    {
        _done = done;
        _cancelled = cancelled;
        Show(graph);
    }

    // Everything at once, so that nothing is drawn halfway.
    private void Show(Graph graph)
    {
        _kind = graph.Kind;
        (_from, _to, _fromY, _toY) = (graph.From, graph.To, graph.FromY, graph.ToY);
        (_across, _up, _third) = (graph.Across, graph.Up, graph.Third);
        (_isLogAcross, _isLogUp, _hasContours) = (graph.IsLogAcross, graph.IsLogUp, graph.HasContours);
        (_turn, _tilt) = (graph.Turn, graph.Tilt);
        foreach (var letter in graph.Letters)
            _sliders[letter.Name] = new GraphSlider(this, letter.Name, letter.Value);

        Rows.Clear();
        for (var i = 0; i < Math.Max(graph.Formulas.Length, Kind.Labels.Length); i++)
            Rows.Add(new GraphRow(this, Kind, i, i < graph.Formulas.Length ? graph.Formulas[i] : ""));

        // No name says that all of them may have changed.
        OnPropertyChanged(string.Empty);
        Draw();
    }

    // Which kind

    /// <summary>What there is to know of the kind that is drawn.</summary>
    public GraphKindFacts Kind => GraphKindFacts.Of(_kind);

    public bool IsCurve
    {
        get => _kind == GraphKind.Curve;
        set => Choose(GraphKind.Curve, value);
    }

    public bool IsPolar
    {
        get => _kind == GraphKind.Polar;
        set => Choose(GraphKind.Polar, value);
    }

    public bool IsPath
    {
        get => _kind == GraphKind.Path;
        set => Choose(GraphKind.Path, value);
    }

    public bool IsMap
    {
        get => _kind == GraphKind.Map;
        set => Choose(GraphKind.Map, value);
    }

    public bool IsSurface
    {
        get => _kind == GraphKind.Surface;
        set => Choose(GraphKind.Surface, value);
    }

    public bool IsVectors
    {
        get => _kind == GraphKind.Vectors;
        set => Choose(GraphKind.Vectors, value);
    }

    // Of the buttons beside each other, the one that goes out says so too.
    private void Choose(GraphKind kind, bool isChosen)
    {
        if (!isChosen || kind == _kind)
            return;

        _left[Shared(_kind)] = AsTyped();
        Show(_left.TryGetValue(Shared(kind), out var left) ? left with { Kind = kind } : GraphKindFacts.Of(kind).Fresh);

        // A map and a surface are two ways to look at one formula.
        static GraphKind Shared(GraphKind kind) => kind == GraphKind.Surface ? GraphKind.Map : kind;
    }

    // What is typed

    /// <summary>The formulas, one on each line.</summary>
    public ObservableCollection<GraphRow> Rows { get; } = [];

    /// <summary>One for each letter in the formulas that stands for a number.</summary>
    public ObservableCollection<GraphSlider> Sliders { get; } = [];

    public bool HasSliders => Sliders.Count > 0;

    public string From
    {
        get => _from;
        set => Set(ref _from, value ?? "");
    }

    public string To
    {
        get => _to;
        set => Set(ref _to, value ?? "");
    }

    public string FromY
    {
        get => _fromY;
        set => Set(ref _fromY, value ?? "");
    }

    public string ToY
    {
        get => _toY;
        set => Set(ref _toY, value ?? "");
    }

    /// <summary>The name of the axis across, or nothing.</summary>
    public string Across
    {
        get => _across;
        set => Set(ref _across, value ?? "");
    }

    /// <summary>The name of the axis going up, or nothing.</summary>
    public string Up
    {
        get => _up;
        set => Set(ref _up, value ?? "");
    }

    /// <summary>The name of the height or of the colours, or nothing.</summary>
    public string Third
    {
        get => _third;
        set => Set(ref _third, value ?? "");
    }

    /// <summary>What the last of these is called in its box while it is empty.</summary>
    public string ThirdHint => IsSurface ? "Height" : "Colour";

    /// <summary>An angle and a distance need no name.</summary>
    public bool HasNames => !IsPolar;

    public bool HasThird => IsMap || IsSurface;

    public bool IsLogAcross
    {
        get => _isLogAcross;
        set
        {
            if (!SetField(ref _isLogAcross, value))
                return;

            MoveFrom();
            Draw();
        }
    }

    // A logarithmic axis has no place for 0 or less, where most graphs begin,
    // so without this the box would seem to do nothing. Three powers of ten
    // are shown, and what was there before comes back with the ordinary axis.
    private void MoveFrom()
    {
        if (IsLogAcross && GraphFormula.ReadNumber(From) <= 0 && GraphFormula.ReadNumber(To) is > 0 and var to)
        {
            var from = Math.Pow(10, Math.Floor(Math.Log10(to)) - 3).ToString("0.###############", CultureInfo.InvariantCulture);
            _movedFrom = (From, from);
            SetField(ref _from, from, nameof(From));
        }
        else if (!IsLogAcross && _movedFrom is var (before, after) && From == after)
        {
            SetField(ref _from, before, nameof(From));
        }
    }

    public bool IsLogUp
    {
        get => _isLogUp;
        set => Set(ref _isLogUp, value);
    }

    public bool HasContours
    {
        get => _hasContours;
        set => Set(ref _hasContours, value);
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (SetField(ref field, value, name))
            Draw();
    }

    // What it looks like

    /// <summary>What to draw of the formulas that can be, or the last that could, or null for nothing yet.</summary>
    public GraphPlot? Plot
    {
        get => _plot;
        private set => SetField(ref _plot, value);
    }

    /// <summary>How far a surface is turned, in degrees. The entry keeps it.</summary>
    public double Turn
    {
        get => _turn;
        set => Look(ref _turn, value);
    }

    public double Tilt
    {
        get => _tilt;
        set => Look(ref _tilt, value);
    }

    // Seen from another side it is still the same plot.
    private void Look(ref double field, double value, [CallerMemberName] string name = "")
    {
        if (SetField(ref field, value, name))
            OnPropertyChanged(nameof(IsTurned));
    }

    public bool IsTurned => IsSurface && (Degrees(Turn), Degrees(Tilt)) != (Graph.FirstTurn, Graph.FirstTilt);

    public void TurnBack() => (Turn, Tilt) = (Graph.FirstTurn, Graph.FirstTilt);

    // From 0 to 359, however often it went around.
    private static int Degrees(double angle) => (int)Math.Round((angle % 360 + 360) % 360) % 360;

    /// <summary>What is wrong with more than one formula, such as where x begins, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    public bool IsEmpty => Rows.All(row => row.IsBlank);

    /// <summary>Whether one of two formulas that belong together is still to be written.</summary>
    public bool NeedsAnother => Kind.IsPair && !IsEmpty && Rows.Any(row => row.IsBlank);

    public bool CanAdd => Rows.Count < Kind.Most && !Rows[^1].IsBlank;

    /// <summary>One that would lose a formula on the way to the entry is not done yet.</summary>
    public bool CanFinish => !IsEmpty && !NeedsAnother && Problem is null && Rows.All(row => row.Problem is null);

    // Each formula is drawn or says why not, whatever the others do.
    internal void Draw()
    {
        var number = 0;
        foreach (var row in Rows)
        {
            row.Read(Kind.Variables);
            row.CanBeRemoved = Rows.Count > 1 && !Kind.IsPair;
            row.Number = row.IsBlank || row.Problem is not null ? Math.Min(number, Graph.MostCurves - 1) : number++;
        }

        ShowSliders();

        string? problem = null;
        var plot = number < Kind.Labels.Length ? null : GraphPlot.Of(Drawn(), out problem);
        Problem = problem;
        // A formula is unfinished at every other key. The graph stays meanwhile,
        // or it would blink. One of another kind is no help.
        if (plot is not null || IsEmpty || NeedsAnother || Plot?.IsOf(_kind) == false)
            Plot = plot;
        foreach (var name in new[] { nameof(IsEmpty), nameof(NeedsAnother), nameof(CanAdd), nameof(CanFinish) })
            OnPropertyChanged(name);
    }

    // Those that stay are the same ones as before, or the one being dragged
    // would be lost.
    private void ShowSliders()
    {
        var letters = Rows.SelectMany(row => row.Letters).Distinct().Order().ToList();
        foreach (var gone in Sliders.Where(slider => !letters.Contains(slider.Letter) || _sliders[slider.Letter] != slider).ToList())
            Sliders.Remove(gone);
        for (var i = 0; i < letters.Count; i++)
        {
            if (!_sliders.TryGetValue(letters[i], out var slider))
                _sliders[letters[i]] = slider = new GraphSlider(this, letters[i], "1");
            if (i >= Sliders.Count || Sliders[i] != slider)
                Sliders.Insert(i, slider);
        }

        OnPropertyChanged(nameof(HasSliders));
    }

    private Graph AsTyped() => new([.. Rows.Select(row => row.Text)], From, To, Across, Up)
    {
        Kind = _kind,
        FromY = FromY,
        ToY = ToY,
        Third = Third,
        Letters = Sliders.Count == 0 ? [] : [.. Sliders.Select(slider => new GraphLetter(slider.Letter, slider.Text))],
        IsLogAcross = IsLogAcross,
        IsLogUp = IsLogUp,
        HasContours = HasContours,
        Turn = Degrees(Turn),
        Tilt = Degrees(Tilt),
    };

    private Graph Drawn() => AsTyped() with
    {
        Formulas = [.. Rows.Where(row => !row.IsBlank && row.Problem is null).Select(row => row.Text.Trim())],
        From = From.Trim(),
        To = To.Trim(),
        FromY = FromY.Trim(),
        ToY = ToY.Trim(),
        Across = Across.Trim(),
        Up = Up.Trim(),
        Third = Third.Trim(),
    };

    // Steps

    public void StartWith(GraphStart start)
    {
        ArgumentNullException.ThrowIfNull(start);

        Show(start.Graph with { Kind = _kind });
    }

    public void AddCurve()
    {
        if (!CanAdd)
            return;

        Rows.Add(new GraphRow(this, Kind, Rows.Count, ""));
        Draw();
    }

    public void Remove(GraphRow row)
    {
        if (Rows.Count > 1 && !Kind.IsPair && Rows.Remove(row))
            Draw();
    }

    public void Clear()
    {
        Sliders.Clear();
        _sliders.Clear();
        Show(Kind.Fresh);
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

    internal GraphRow(GraphViewModel sheet, GraphKindFacts kind, int place, string text)
    {
        _sheet = sheet;
        _text = text;
        // Several curves are all called y. Of a pair, each has a name of its own.
        Label = kind.Labels[kind.IsPair ? place : 0];
        Hint = kind.Hints[kind.IsPair ? place : 0];
        HasLine = kind.Most == Graph.MostCurves;
    }

    /// <summary>What stands before it, such as "y".</summary>
    public string Label { get; }

    /// <summary>An example, while there is nothing.</summary>
    public string Hint { get; }

    /// <summary>Whether it is one of several curves, with a colour of its own.</summary>
    public bool HasLine { get; }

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

    /// <summary>The letters in it that stand for a number.</summary>
    internal ImmutableArray<char> Letters { get; private set; } = [];

    internal void Read(GraphVariables over)
    {
        var reading = IsBlank ? null : GraphFormula.Read(Text, over);
        Problem = reading?.Problem;
        // Halfway through a name nobody can say, and the sliders stay.
        Letters = reading is null ? [] : reading.Letters ?? Letters;
    }

    /// <summary>Why it can't be drawn, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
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

/// <summary>The number a letter stands for, to drag or to type.</summary>
public sealed class GraphSlider : ViewModelBase
{
    // How far a slider goes at first, and in how many steps.
    private const double Usual = 5, Steps = 100;

    private readonly GraphViewModel _sheet;
    private string _text;

    internal GraphSlider(GraphViewModel sheet, char letter, string text)
    {
        _sheet = sheet;
        Letter = letter;
        _text = text;
        FitAround();
    }

    public char Letter { get; }

    /// <summary>The number as typed, or as the slider says.</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (!SetField(ref _text, value ?? ""))
                return;

            FitAround();
            foreach (var name in new[] { nameof(Least), nameof(Most), nameof(Step), nameof(Number) })
                OnPropertyChanged(name);
            _sheet.Draw();
        }
    }

    public double Number
    {
        get => GraphFormula.ReadNumber(Text) ?? 0;
        set
        {
            // A slider hands back what was typed, which can be finer than its steps.
            if (Math.Abs(value - Number) < Step / 1000)
                return;

            var number = Math.Round(value / Step) * Step;
            if (Math.Abs(number - Number) > Step / 1000 && SetField(ref _text, Written(number), nameof(Text)))
                _sheet.Draw();
        }
    }

    public double Least { get; private set; }

    public double Most { get; private set; }

    /// <summary>From one place of the slider to the next.</summary>
    public double Step => Most / Steps;

    // A typed number is always within reach, with room on both sides.
    private void FitAround()
    {
        var number = GraphFormula.ReadNumber(Text) ?? 0;
        var size = Math.Abs(number);
        Most = size == 0 || size is >= Usual / Steps and <= Usual ? Usual : 2 * size;
        Least = number < 0 ? -Most : 0;
    }

    private static string Written(double number) =>
        Math.Round(number, 12).ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
}
