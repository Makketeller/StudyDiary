// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Collections.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>
/// Sets the letters of a page as a PDF engine reports them: every letter of a
/// line 5 wide and 10 high, and a line without places between two lines.
/// </summary>
internal sealed class PageWriter
{
    public const double LetterWidth = 5;

    private readonly ImmutableArray<PageLetter>.Builder _letters = ImmutableArray.CreateBuilder<PageLetter>();

    /// <param name="top">Where the line is. Lines of a paragraph are 12 apart.</param>
    /// <param name="isBroken">True when its last word goes on in the next line.</param>
    /// <param name="isMath">True for signs from a font for formulas.</param>
    public PageWriter Line(
        string text, double left, double top, bool isBroken = false, double size = 10, bool isMath = false)
    {
        foreach (var letter in text)
        {
            _letters.Add(At(letter, left, top, size) with { IsMath = isMath && letter != ' ' });
            left += LetterWidth * size / 10;
        }

        if (isBroken)
            _letters.Add(At('-', left, top, size) with { BreaksWord = true });
        else
            _letters.Add(new('\n', default, 0));
        return this;
    }

    /// <summary>A part of a line, with nothing that ends it.</summary>
    public PageWriter Part(string text, double left, double top, double size = 10, bool isMath = false)
    {
        Line(text, left, top, size: size, isMath: isMath);
        _letters.RemoveAt(_letters.Count - 1);
        return this;
    }

    public bool Has(string words) => All.Contains(words, StringComparison.Ordinal);

    private string All => string.Concat(_letters.Select(letter => letter.Character));

    /// <summary>Lines under each other. One that ends in "¬" breaks a word.</summary>
    public PageWriter Lines(double left, double top, params string[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
            Line(lines[i].TrimEnd('¬'), left, top + 12 * i, lines[i].EndsWith('¬'));
        return this;
    }

    public PageText Read() => new(_letters.ToImmutable());

    /// <summary>The first letter of some words, which must be in one line.</summary>
    public int IndexOf(string words) =>
        All.IndexOf(words, StringComparison.Ordinal) is var at and >= 0
            ? at
            : throw new ArgumentException($"“{words}” is not on the page.", nameof(words));

    private static PageLetter At(char letter, double left, double top, double size) => new(
        letter, new PageRect(left, top, left + LetterWidth * size / 10, top + size), top + 0.8 * size);
}
