// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Writes a formula within a line of text so that it means the same without
/// its layout: "m²" and not "m2", and a root with brackets around what stands
/// under its bar. What has no letter of its own in Unicode, such as a small
/// "F" or a small word, stays as it was. A picture of the passage shows it as it is set.
/// </summary>
internal static class FormulaInText
{
    public const char Root = '√';

    private const string Usual = "0123456789+−-=()";
    private const string Raised = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁻⁼⁽⁾";
    private const string Lowered = "₀₁₂₃₄₅₆₇₈₉₊₋₋₌₍₎";
    private const string UsualLetters = "aehijklmnoprstuvx";
    private const string LoweredLetters = "ₐₑₕᵢⱼₖₗₘₙₒₚᵣₛₜᵤᵥₓ";

    private enum Height
    {
        OnTheLine,
        Above,
        Below,
    }

    /// <summary>
    /// How to write the letters of a line that are to be written another way.
    /// Nothing for a space that is to go.
    /// </summary>
    public static ImmutableDictionary<int, string> Write(
        ImmutableArray<PageLetter> letters, TextRange line, double baseline, double size)
    {
        var written = ImmutableDictionary.CreateBuilder<int, string>();
        var placed = Enumerable.Range(line.Start, line.End - line.Start)
            .Where(at => letters[at].HasPlace && !char.IsWhiteSpace(letters[at].Character)).ToList();
        // Words set at an angle, as beside a figure, climb letter by letter.
        if (3 * placed.Count(at => Math.Abs(letters[at].Baseline - baseline) < 0.05 * size) >= placed.Count)
            WriteSmall(letters, placed, baseline, size, written);
        WriteRoots(letters, placed, written);
        return written.ToImmutable();
    }

    private static void WriteSmall(
        ImmutableArray<PageLetter> letters, List<int> placed, double baseline, double size,
        ImmutableDictionary<int, string>.Builder written)
    {
        // What the small letters belong to. The parts of a fraction are small
        // too, and stand apart from the letter before them.
        int? on = null;
        for (var i = 0; i < placed.Count;)
        {
            var height = HeightOf(letters[placed[i]]);
            if (height == Height.OnTheLine)
            {
                on = placed[i++];
                continue;
            }

            var end = i + 1;
            while (end < placed.Count && HeightOf(letters[placed[end]]) == height)
                end++;

            var run = placed[i..end];
            if (on is { } letter
                && letters[run[0]].Box.Left - letters[letter].Box.Right < 0.3 * size
                && !BelongsToTheNext(run, letter, end)
                && !IsAWord(run) && !IsHalf(run[^1], end)
                && run.TrueForAll(at => Small(letters[at].Character, height) is not null))
            {
                Leave(i == 0 ? run[0] : placed[i - 1], run[^1]);
                foreach (var at in run)
                    written[at] = Small(letters[at].Character, height)!.Value.ToString();
            }

            i = end;
        }

        Height HeightOf(PageLetter letter)
        {
            var above = baseline - letter.Baseline;
            // The font of a minus can say that it is as high as any.
            var isLarge = letter.Box.Height > 0.82 * size && letter.Character is not ('+' or '−');
            return isLarge || letter.Character == Root ? Height.OnTheLine
                : above > 0.15 * size ? Height.Above
                : above < -0.08 * size ? Height.Below
                : Height.OnTheLine;
        }

        // A number that points to a note can stand before a word, as in a list
        // of universities.
        bool BelongsToTheNext(List<int> run, int before, int end) =>
            end < placed.Count && char.IsLetter(letters[placed[end]].Character)
            && Enumerable.Range(before, run[0] - before).Any(at => char.IsWhiteSpace(letters[at].Character))
            && letters[placed[end]].Box.Left - letters[run[^1]].Box.Right
                < letters[run[0]].Box.Left - letters[before].Box.Right;

        bool IsAWord(List<int> run) => run.Count > 1 && run.TrueForAll(at => char.IsLetter(letters[at].Character));

        // Such as the minus of "−1" where the "1" was not seen to be small.
        bool IsHalf(int last, int end) =>
            end < placed.Count && Math.Abs(letters[placed[end]].Baseline - letters[last].Baseline) < 0.05 * size;

        // The engine takes a step up or down for a space.
        void Leave(int from, int to)
        {
            for (var at = from + 1; at < to; at++)
            {
                if (char.IsWhiteSpace(letters[at].Character))
                    written[at] = "";
            }
        }
    }

    private static char? Small(char letter, Height height) =>
        Usual.IndexOf(letter) is var sign and >= 0 ? (height == Height.Above ? Raised : Lowered)[sign]
        : height == Height.Above ? (letter == 'n' ? 'ⁿ' : null)
        : UsualLetters.IndexOf(letter) is var at and >= 0 ? LoweredLetters[at]
        : null;

    // Its bar is part of what is drawn of the sign (see PdfiumDocument).
    private static void WriteRoots(
        ImmutableArray<PageLetter> letters, List<int> placed, ImmutableDictionary<int, string>.Builder written)
    {
        // From the last, so that a root in a root is closed first.
        for (var i = placed.Count - 1; i >= 0; i--)
        {
            var root = letters[placed[i]];
            if (root.Character != Root)
                continue;

            var under = placed.Skip(i + 1).TakeWhile(at => letters[at].Box.CentreX < root.Reach.Right).ToList();
            // The top of a fraction with the root under it can come in between.
            if (under.Count == 0 || under.Exists(at => letters[at].Box.CentreY < root.Reach.Top))
                continue;

            for (var at = placed[i] + 1; at < under[0]; at++)
                written[at] = "";
            // One letter needs no brackets, with an index or without.
            if (under.Count(at => !written.ContainsKey(at)) < 2)
                continue;

            written[placed[i]] = $"{Root}(";
            written[under[^1]] = written.GetValueOrDefault(under[^1], PageText.Plain(letters[under[^1]].Character)) + ")";
        }
    }
}
