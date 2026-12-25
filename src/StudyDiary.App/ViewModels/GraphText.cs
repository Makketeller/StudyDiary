// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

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

        var code = new StringBuilder();
        foreach (var formula in graph.Formulas)
            Add("y", formula);
        Add("from", graph.From);
        Add("to", graph.To);
        if (graph.Across.Length > 0)
            Add("across", graph.Across);
        if (graph.Up.Length > 0)
            Add("up", graph.Up);

        return code.ToString(0, code.Length - 1);

        void Add(string key, string value) => code.Append(key).Append('=')
            .Append(MarksInAPart().Replace(value.Trim(), mark => $"%{(int)mark.Value[0]:X2}")).Append(';');
    }

    /// <summary>
    /// The graph a code says. What it leaves out is what the sheet begins
    /// with, and a key from a later version is passed over.
    /// </summary>
    public static Graph Read(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var parts = code.Split(';').Select(part => part.Split('=', 2)).Where(part => part.Length == 2)
            .Select(part => (Key: part[0].Trim().ToLowerInvariant(), Value: Unmarked(part[1].Trim()))).ToList();

        return new(
            [.. parts.Where(part => part.Key == "y").Select(part => part.Value).Take(Graph.MostCurves)],
            Last("from") ?? "-10", Last("to") ?? "10", Last("across") ?? "", Last("up") ?? "");

        string? Last(string key) => parts.LastOrDefault(part => part.Key == key).Value;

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
