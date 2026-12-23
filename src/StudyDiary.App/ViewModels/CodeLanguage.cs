// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One programming language, as far as colouring it goes. Languages are data,
/// so adding one is adding it to <see cref="All"/>; <see cref="CodeReader"/>
/// holds what they have in common. Comments and strings are regular
/// expressions, in which "^" and "$" are the ends of a line. One left open
/// must run to the end of its line or of the code, as in an editor.
/// </summary>
/// <param name="Title">What people call it.</param>
/// <param name="Names">What may stand after the ``` that opens a block. The app writes the first.</param>
/// <param name="Keywords">Separated by spaces.</param>
/// <param name="KeywordInPlace">Words that are keywords only in some places, if any.</param>
public sealed record CodeLanguage(
    string Title, string[] Names, string Comment, string Text, string Keywords, string? KeywordInPlace = null)
{
    private const string SlashComment = @"//.*|/\*[\s\S]*?(?:\*/|\z)";
    private const string HashComment = "#.*";
    private const string DoubleQuoted = @"""(?:[^""\\\n]|\\[\s\S])*""?";
    private const string SingleQuoted = @"'(?:[^'\\\n]|\\[\s\S])*'?";
    private const string TripleQuoted = @"""""""(?:[^\\]|\\[\s\S])*?(?:""""""|\z)";

    // #include, #if, #region: a line for the compiler.
    private const string Directive = @"^[ \t]*\#[ \t]*[a-z]+\b";

    // After a name, a number or a closing bracket, ' is a transpose.
    private const string NoTranspose = @"(?<![\w)\]}'.])";

    /// <summary>Every language, in the order they are offered.</summary>
    public static IReadOnlyList<CodeLanguage> All { get; } =
    [
        new("Python", ["python", "py", "python3"],
            HashComment,
            $@"(?i:\b[rbuft]{{1,2}})?(?:{TripleQuoted}|'''(?:[^\\]|\\[\s\S])*?(?:'''|\z)|{DoubleQuoted}|{SingleQuoted})",
            "False None True and as assert async await break class continue def del elif else except "
            + "finally for from global if import in is lambda nonlocal not or pass raise return try "
            + "while with yield",
            // "match" is a common name too: only a line such as "match x:" is the keyword.
            @"\b(?:match|case)\b(?<=^[ \t]*\w+)(?=[^=\n]*:[ \t]*(?:\#.*)?$|[ \t]+[^=\s].*:)"),

        new("MATLAB", ["matlab", "octave", "m"],
            // %{ and %} stand alone on their lines. After ... a line is a comment.
            @"^[ \t]*%\{[ \t]*$[\s\S]*?(?:^[ \t]*%\}[ \t]*$|\z)|%.*|\.\.\..*",
            $@"{NoTranspose}'(?:[^'\n]|'')*'?|""(?:[^""\n]|"""")*""?",
            "break case catch classdef continue else elseif end for function global if otherwise "
            + "parfor persistent return spmd switch try while",
            // Sections of a class or a function. Elsewhere they are names.
            @"\b(?:properties|methods|events|enumeration|arguments)\b(?<=^[ \t]*\w+)(?=[ \t]*(?:\(.*\)[ \t]*)?(?:%.*)?$)"),

        new("C#", ["c#", "csharp", "cs"],
            SlashComment,
            @"\$*(?<quotes>""{3,})[\s\S]*?(?:\k<quotes>(?!"")|\z)"
            + @"|(?:\$@|@\$?)""(?:[^""]|"""")*""?"
            + $@"|\$?{DoubleQuoted}|{SingleQuoted}",
            "abstract as async await base bool break byte case catch char checked class const continue "
            + "decimal default delegate do double else enum event explicit extern false finally fixed "
            + "float for foreach get goto if implicit in init int interface internal is lock long "
            + "nameof namespace new null object operator out override params partial private protected "
            + "public readonly record ref required return sbyte sealed set short sizeof stackalloc "
            + "static string struct switch this throw true try typeof uint ulong unchecked unsafe "
            + "ushort using var virtual void volatile when where while with yield",
            Directive),

        new("C, C++", ["c++", "cpp", "cxx", "cc", "c", "h", "hpp"],
            SlashComment,
            $@"\b(?:u8|[uUL])?R""(?<mark>[^()\\\s]{{0,16}})\([\s\S]*?(?:\)\k<mark>""|\z)|{DoubleQuoted}|{SingleQuoted}",
            "alignas alignof auto bool break case catch char class concept const const_cast consteval "
            + "constexpr constinit continue co_await co_return co_yield decltype default delete do "
            + "double dynamic_cast else enum explicit export extern false float for friend goto if "
            + "inline int long mutable namespace new noexcept nullptr operator private protected "
            + "public register reinterpret_cast requires restrict return short signed sizeof static "
            + "static_assert static_cast struct switch template this thread_local throw true try "
            + "typedef typeid typename union unsigned using virtual void volatile wchar_t while",
            Directive),

        new("Java", ["java"],
            SlashComment,
            $"{TripleQuoted}|{DoubleQuoted}|{SingleQuoted}",
            "abstract assert boolean break byte case catch char class const continue default do double "
            + "else enum extends false final finally float for goto if implements import instanceof int "
            + "interface long native new null package private protected public record return sealed "
            + "short static strictfp super switch synchronized this throw throws transient true try "
            + "var void volatile while yield"),

        new("JavaScript, TypeScript", ["javascript", "js", "jsx", "typescript", "ts", "tsx"],
            SlashComment,
            $@"`(?:[^`\\]|\\[\s\S])*`?|{DoubleQuoted}|{SingleQuoted}",
            "abstract as async await break case catch class const continue debugger default delete do "
            + "else enum export extends false finally for from function if implements import in "
            + "instanceof interface let new null of private protected public readonly return static "
            + "super switch this throw true try typeof undefined var void while with yield",
            @"\btype(?=[ \t]+\w+[ \t]*[=<])"),

        new("Julia", ["julia", "jl"],
            @"\#=[\s\S]*?(?:=\#|\z)|\#.*",
            $@"{TripleQuoted}|{DoubleQuoted}|{NoTranspose}'(?:[^'\\\n]|\\[^\n][^'\n]*)'",
            "baremodule begin break catch const continue do else elseif end export false finally for "
            + "function global if import in isa let local macro module quote return struct true try "
            + "using where while",
            @"\b(?:mutable(?=[ \t]+struct\b)|(?:abstract|primitive)(?=[ \t]+type\b)|(?<=\b(?:abstract|primitive)[ \t]+)type\b)"),

        new("R", ["r"],
            HashComment,
            $@"\b[rR]""\([\s\S]*?(?:\)""|\z)|{DoubleQuoted}|{SingleQuoted}",
            "FALSE Inf NA NULL NaN TRUE break else for function if in next repeat return while"),
    ];

    private static readonly Dictionary<string, CodeLanguage> ByName = All
        .SelectMany(language => language.Names, (language, name) => (language, name))
        .ToDictionary(pair => pair.name, pair => pair.language, StringComparer.OrdinalIgnoreCase);

    // Made when the language is first met, and kept.
    private readonly Lazy<Regex> _pattern = new(() => CodeReader.PatternFor(
        Comment, Text, KeywordInPlace is null ? [] : [KeywordInPlace], Keywords.Split(' ')));

    internal Regex Pattern => _pattern.Value;

    /// <summary>The language with this name, or null for one the app does not know.</summary>
    public static CodeLanguage? Named(string? name) =>
        name is null ? null : ByName.GetValueOrDefault(name);
}
