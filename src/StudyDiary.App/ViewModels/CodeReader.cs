// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>What a piece of code is, which decides its colour.</summary>
public enum CodeKind
{
    Plain,
    Keyword,
    Text,
    Number,
    Comment,
}

/// <summary>Some code of one kind. A line break is a "\n" in the text.</summary>
public sealed record CodePiece(string Text, CodeKind Kind = CodeKind.Plain);

/// <summary>
/// Cuts code into pieces to colour. It knows no grammar: it finds comments,
/// strings, numbers and keywords, which is what makes code easier to read, and
/// leaves the rest plain. Put together, the pieces are always the code itself.
/// </summary>
public static class CodeReader
{
    private const string Digits = @"\d+(?:['_]?\d+)*";

    // 0xFF, 1_000, 1'000, 2.5e-3f, 3j and .5, but only the 1 of "1.ToString()",
    // "1..5" and "1./x".
    private const string Number =
        @"0[xXbBoO][\da-fA-F_]+\w*"
        + $@"|(?:{Digits}(?:\.(?:{Digits}|(?=[eE][+-]?\d)|(?![\w.*/\\^'])))?|(?<![\w.])\.{Digits})(?:[eE][+-]?\d+)?\w*";

    // Not after a dot, as in "x.default", unless there are more of them, as in
    // "...new"; nor after C#'s @, which makes a keyword a name.
    private const string NotAMember = @"(?<!(?:^|[^.])\.|@)";

    /// <param name="language">As written after the ```, or null.</param>
    public static ImmutableArray<CodePiece> Read(string code, string? language)
    {
        ArgumentNullException.ThrowIfNull(code);

        if (CodeLanguage.Named(language) is not { } known)
            return [new CodePiece(code)];

        var pieces = ImmutableArray.CreateBuilder<CodePiece>();
        var done = 0;
        foreach (Match match in known.Pattern.Matches(code))
        {
            var kind = KindOf(match);
            if (kind == CodeKind.Plain)
                continue;

            if (match.Index > done)
                pieces.Add(new CodePiece(code[done..match.Index]));
            pieces.Add(new CodePiece(match.Value, kind));
            done = match.Index + match.Length;
        }

        if (done < code.Length)
            pieces.Add(new CodePiece(code[done..]));
        return pieces.ToImmutable();
    }

    /// <summary>
    /// One expression for everything in a language. The first alternative that
    /// fits wins, so a # in a string is no comment and a word in a comment is
    /// no keyword. The last one takes every other name whole, which keeps the
    /// "if" in "x_if" and the 1 in "x1" from being found on their own.
    /// </summary>
    internal static Regex PatternFor(
        string comment, string text, IEnumerable<string> keywordsInPlace, IEnumerable<string> keywords)
    {
        var words = $@"{NotAMember}\b(?:{string.Join('|', keywords)})\b";

        return new Regex(
            $"(?<comment>{comment})|(?<text>{text})"
            + $"|(?<keyword>{string.Join('|', [.. keywordsInPlace, words])})"
            + $@"|(?<number>{Number})|[\p{{L}}_]\w*",
            RegexOptions.Multiline | RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);
    }

    private static CodeKind KindOf(Match match) =>
        match.Groups["comment"].Success ? CodeKind.Comment
        : match.Groups["text"].Success ? CodeKind.Text
        : match.Groups["keyword"].Success ? CodeKind.Keyword
        : match.Groups["number"].Success ? CodeKind.Number
        : CodeKind.Plain;
}
