// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.Domain.Papers;

/// <summary>
/// What a paper's BibTeX says about it, in plain words. Whatever is missing is
/// empty or null.
/// </summary>
/// <param name="Authors">In the order of the paper.</param>
/// <param name="HasMoreAuthors">True for a list that ends in "and others".</param>
/// <param name="PublishedIn">The journal, or for other work the book, school or publisher.</param>
public sealed record BibTeXReference(
    string? Title,
    ImmutableArray<PersonName> Authors,
    bool HasMoreAuthors,
    string? Year,
    string? PublishedIn)
{
    /// <summary>
    /// Reads the first reference in the text, or null when there is none. Never
    /// throws: people paste all kinds of things.
    /// </summary>
    public static BibTeXReference? Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (BibTeXFields.ReadFirst(text) is not { } fields)
            return null;

        var (authors, hasMore) = AuthorsIn(FirstOf("author", "editor") ?? "");
        return new(
            Title: Words("title"),
            authors,
            hasMore,
            Year: Words("year") ?? YearOf(Words("date")),
            PublishedIn: Words("journal", "journaltitle", "booktitle", "school", "institution", "publisher"));

        string? FirstOf(params string[] names) => names
            .Select(fields.GetValueOrDefault)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        string? Words(params string[] names) =>
            FirstOf(names) is { } value && LaTeXText.ToPlain(value) is { Length: > 0 } words ? words : null;
    }

    // Newer references have a whole date, such as 2024-03-01.
    private static string? YearOf(string? date) => date is { Length: > 4 } ? date[..4] : date;

    private static (ImmutableArray<PersonName> Authors, bool HasMore) AuthorsIn(string list)
    {
        var names = LaTeXText.SplitOutsideBraces(list, " and ");
        var hasMore = names.RemoveAll(name => name.Equals("others", StringComparison.OrdinalIgnoreCase)) > 0;

        return ([.. names.Select(NameIn).Where(name => name.Last != "")], hasMore);
    }

    // The three ways BibTeX has to write a name: "First von Last",
    // "von Last, First" and "von Last, Jr, First".
    private static PersonName NameIn(string name)
    {
        var parts = LaTeXText.SplitOutsideBraces(name, ",");
        if (parts.Count > 2)
            return new(LaTeXText.ToPlain(parts[2]), LaTeXText.ToPlain($"{parts[0]} {parts[1]}"));
        if (parts.Count == 2)
            return new(LaTeXText.ToPlain(parts[1]), LaTeXText.ToPlain(parts[0]));

        var words = LaTeXText.SplitOutsideBraces(name, " ");
        if (words.Count > 0 && IsAGroup(words[^1]))
            return new("", LaTeXText.ToPlain(name));

        // The family name is the last word, and starts earlier at a word in
        // small letters, such as "van". Braces hold a name together.
        var last = words.FindIndex(IsInSmallLetters);
        if (last < 0)
            last = words.Count - 1;

        return last <= 0
            ? new("", LaTeXText.ToPlain(name))
            : new(
                LaTeXText.ToPlain(string.Join(' ', words[..last])),
                LaTeXText.ToPlain(string.Join(' ', words[last..])));
    }

    // Braces should hold these together too, but arXiv leaves them out.
    private static bool IsAGroup(string lastWord) =>
        lastWord.Equals("Collaboration", StringComparison.OrdinalIgnoreCase)
        || lastWord.Equals("Consortium", StringComparison.OrdinalIgnoreCase);

    private static bool IsInSmallLetters(string word) => char.IsLower(word[0]);
}
