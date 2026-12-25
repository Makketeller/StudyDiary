// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How a graph is written in a text: as markdown writes an image, with what to
/// draw where an image has its file,
/// <c>![Graph of sin(x)/x](&lt;graph:y=sin(x)/x;from=-15;to=15&gt;)</c>. The
/// pointed brackets are markdown's own, for an address with spaces and
/// brackets in it.
/// </summary>
public static partial class GraphText
{
    private const string Scheme = "graph:";

    // What would end a part, the address or the formula of a line, or what
    // markdown would read as something else. Written as %3B and so on, as in
    // any address.
    [GeneratedRegex(@"[%;<>\\&$`\[\]""\p{Cc}]")]
    private static partial Regex MarksInAPart();

    [GeneratedRegex(@"%([0-9A-F]{2})")]
    private static partial Regex WrittenMark();

    /// <summary>What an image's address says to draw, or null when it is no graph.</summary>
    public static string? CodeIn(string? address) =>
        address is not null && address.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase) && address.Length > Scheme.Length
            ? address[Scheme.Length..]
            : null;

    /// <summary>The graph as a code. Names that are empty are left out.</summary>
    public static string CodeOf(Graph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var kind = GraphKindFacts.Of(graph.Kind);
        var code = new StringBuilder();
        if (graph.Kind != GraphKind.Curve)
            Add("kind", NameOf(graph.Kind));
        for (var i = 0; i < graph.Formulas.Length; i++)
            Add(kind.Keys[kind.IsPair ? i : 0], graph.Formulas[i]);
        Add("from", graph.From);
        Add("to", graph.To);
        if (kind.HasSecond)
        {
            Add("yfrom", graph.FromY);
            Add("yto", graph.ToY);
        }

        foreach (var letter in graph.Letters)
            Add("with", $"{letter.Name}={letter.Value.Trim()}");
        AddUnless("across", graph.Across, "");
        AddUnless("up", graph.Up, "");
        AddUnless("third", graph.Third, "");
        if (graph.IsLogAcross)
            Add("log", "across");
        if (graph.IsLogUp)
            Add("log", "up");
        if (graph is { Kind: GraphKind.Map, HasContours: false })
            Add("contours", "no");
        if (graph.Kind == GraphKind.Surface)
        {
            AddUnless("turn", Written(graph.Turn), Written(Graph.FirstTurn));
            AddUnless("tilt", Written(graph.Tilt), Written(Graph.FirstTilt));
        }

        return code.ToString(0, code.Length - 1);

        void Add(string key, string value) => code.Append(key).Append('=')
            .Append(MarksInAPart().Replace(value.Trim(), mark => $"%{(int)mark.Value[0]:X2}")).Append(';');

        void AddUnless(string key, string value, string usual)
        {
            if (value.Trim() != usual)
                Add(key, value);
        }

        static string Written(int degrees) => degrees.ToString(CultureInfo.InvariantCulture);
    }

    private static string NameOf(GraphKind kind) => kind.ToString().ToLowerInvariant();

    /// <summary>
    /// The graph a code says. What it leaves out is what the sheet begins
    /// with, and a key from a later version is passed over.
    /// </summary>
    public static Graph Read(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var parts = code.Split(';').Select(part => part.Split('=', 2)).Where(part => part.Length == 2)
            .Select(part => (Key: part[0].Trim().ToLowerInvariant(), Value: Unmarked(part[1].Trim()))).ToList();

        var kind = Last("kind") is not { } name
            ? GraphKind.Curve
            : Enum.GetValues<GraphKind>().FirstOrDefault(kind => NameOf(kind) == name.ToLowerInvariant(), GraphKind.Unknown);
        if (kind == GraphKind.Unknown)
            return new([], "", "") { Kind = kind };

        var facts = GraphKindFacts.Of(kind);
        var letters = parts.Where(part => part.Key == "with").Select(part => part.Value.Split('=', 2))
            .Where(letter => letter is [{ Length: 1 }, _]).Select(letter => new GraphLetter(letter[0][0], letter[1].Trim())).ToList();
        return new(
            facts.IsPair
                ? [.. facts.Keys.Select(Last).OfType<string>()]
                : [.. parts.Where(part => part.Key == facts.Keys[0]).Select(part => part.Value).Take(facts.Most)],
            Last("from") ?? facts.Fresh.From, Last("to") ?? facts.Fresh.To, Last("across") ?? "", Last("up") ?? "")
        {
            Kind = kind,
            FromY = facts.HasSecond ? Last("yfrom") ?? facts.Fresh.FromY : "",
            ToY = facts.HasSecond ? Last("yto") ?? facts.Fresh.ToY : "",
            Letters = letters.Count == 0 ? [] : [.. letters],
            Third = Last("third") ?? "",
            IsLogAcross = parts.Contains(("log", "across")),
            IsLogUp = parts.Contains(("log", "up")),
            HasContours = Last("contours") != "no",
            Turn = Degrees("turn", Graph.FirstTurn),
            Tilt = Degrees("tilt", Graph.FirstTilt),
        };

        string? Last(string key) => parts.LastOrDefault(part => part.Key == key).Value;

        int Degrees(string key, int usual) =>
            int.TryParse(Last(key), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var degrees) ? degrees : usual;

        static string Unmarked(string value) =>
            WrittenMark().Replace(value, mark => ((char)Convert.ToInt32(mark.Groups[1].Value, 16)).ToString());
    }

    internal static string AddressOf(string code) => $"<{Scheme}{code}>";

    /// <summary>What the tag of a graph says. Review never shows it.</summary>
    public static string LabelOf(Graph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        return "Graph of " + string.Join(" and ", graph.Formulas);
    }
}
