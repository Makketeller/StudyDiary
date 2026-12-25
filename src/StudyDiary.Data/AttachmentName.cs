// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.RegularExpressions;
using StudyDiary.Domain.Entries;

namespace StudyDiary.Data;

/// <summary>
/// The names the app gives attachments: twelve random hexadecimal digits and
/// an extension, such as <c>a3f2c9d1b07e.png</c>. An entry's body refers to
/// one by this name alone, never by a path (DESIGN §7), and nothing that is
/// not such a name is ever looked up.
/// </summary>
public static partial class AttachmentName
{
    [GeneratedRegex(@"(?<![0-9A-Za-z])[0-9a-f]{12}\.(?:png|jpg|gif|webp|bmp)(?![0-9A-Za-z])")]
    private static partial Regex Pattern();

    // A "]" in a label is written "\]", so it does not end it.
    [GeneratedRegex(@"!\[(?<label>(?:\\.|[^\]\\])*)\]\([0-9a-f]{12}\.(?:png|jpg|gif|webp|bmp)(?: ""[^""]*"")?\)")]
    private static partial Regex Reference();

    // A drawn molecule, with its code where an image has its name (FORMAT.md).
    // A code has brackets of its own, and as many that close as that open.
    [GeneratedRegex(@"!\[(?<label>(?:\\.|[^\]\\])*)\]\(smiles:(?:[^()\s]|(?<open>\()|(?<-open>\)))+(?(open)(?!))\)")]
    private static partial Regex Molecule();

    // A graph, with what to draw in the pointed brackets.
    [GeneratedRegex(@"!\[(?<label>(?:\\.|[^\]\\])*)\]\(<graph:[^<>\n]*>\)")]
    private static partial Regex Graph();

    public static bool IsOne(string? text) =>
        text is not null && Pattern().Match(text) is { Success: true } match && match.Length == text.Length;

    /// <summary>True for a line that stands for one image and says nothing else.</summary>
    public static bool IsReference(string line) =>
        Reference().Match(line) is { Success: true } match && match.Length == line.Length;

    /// <summary>Every name in a text, each once, in the order they come.</summary>
    public static IReadOnlyList<string> In(string text) =>
        [.. Pattern().Matches(text).Select(match => match.Value).Distinct()];

    /// <summary>Every image an entry names, in its title or its body.</summary>
    internal static IReadOnlyList<string> In(Entry entry) => In($"{entry.Title}\n{entry.Body}");

    /// <summary>The text with every name in it exchanged for another.</summary>
    public static string Replace(string text, IReadOnlyDictionary<string, string> newNames) =>
        Pattern().Replace(text, match => newNames.GetValueOrDefault(match.Value, match.Value));

    /// <summary>The text with only the label left of every image, drawn molecule and graph.</summary>
    public static string WithoutReferences(string text) =>
        Graph().Replace(Molecule().Replace(Reference().Replace(text, LabelOf), LabelOf), LabelOf);

    // As it was named: in the text a "*" has a backslash before it, or markdown
    // would read it as a mark.
    private static string LabelOf(Match reference) => EscapedMark().Replace(reference.Groups["label"].Value, "$1");

    [GeneratedRegex(@"\\([\\\[\]`*<&$~_])")]
    private static partial Regex EscapedMark();
}
