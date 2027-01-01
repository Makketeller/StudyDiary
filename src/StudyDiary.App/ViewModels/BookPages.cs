// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>One thing in the book that is under the last: a day's name, a post, what was learned.</summary>
/// <param name="Height">How high it is, laid out as wide as a page.</param>
/// <param name="Space">What is left free above it, unless it is the first on a page.</param>
/// <param name="Breaks">
/// Where a page may end within it, from its top and in their order: between two
/// lines, never through one.
/// </param>
internal sealed record BookBlock(double Height, double Space, ImmutableArray<double> Breaks);

/// <summary>What of a block stands on a page. All of it, unless it goes on on the next.</summary>
internal readonly record struct BookPiece(int Day, int Block, double From, double To);

/// <summary>
/// Which days stand on which page of a month in the book (DESIGN §8). A day that
/// fits on a page is never split. A longer one begins under the day before it
/// and goes on over as many pages as it needs.
/// </summary>
internal static class BookPages
{
    /// <param name="days">Each day's blocks, of which the first is its name.</param>
    /// <param name="page">How high a page is.</param>
    /// <param name="heading">How much of the first page the month's name takes.</param>
    public static ImmutableArray<ImmutableArray<BookPiece>> Of(
        IReadOnlyList<ImmutableArray<BookBlock>> days, double page, double heading)
    {
        var pages = ImmutableArray.CreateBuilder<ImmutableArray<BookPiece>>();
        var pieces = ImmutableArray.CreateBuilder<BookPiece>();
        var left = page - heading;

        for (var day = 0; day < days.Count; day++)
        {
            var blocks = days[day];
            var height = blocks.Sum(block => block.Height) + blocks.Skip(1).Sum(block => block.Space);
            // The month's name is never left alone, so its first day begins there.
            if (pieces.Count > 0 && height + blocks[0].Space > left && height <= page)
                TurnOver();

            for (var block = 0; block < blocks.Length; block++)
                Put(blocks, day, block);
        }

        TurnOver();
        return pages.ToImmutable();

        void TurnOver()
        {
            pages.Add(pieces.ToImmutable());
            pieces.Clear();
            left = page;
        }

        void Put(ImmutableArray<BookBlock> blocks, int day, int index)
        {
            var block = blocks[index];
            // A name goes with the first lines under it.
            var with = index == 0 && blocks.Length > 1 ? blocks[1].Space + BookPages.FirstPart(blocks[1]) : 0;
            var from = 0.0;
            while (true)
            {
                var room = left - (pieces.Count == 0 || from > 0 ? 0 : block.Space);
                var rest = block.Height - from;
                if (rest + with <= room || (with > 0 && left == page))
                {
                    Add(block.Height);
                    return;
                }

                var end = with > 0 ? 0 : block.Breaks.LastOrDefault(place => place > from && place - from <= room);
                if (end == 0 && left < page)
                {
                    TurnOver();
                    continue;
                }

                // Nothing is lost of what is higher than a page and has no place
                // to break: it is cut.
                end = end == 0 ? from + room : end;
                Add(end);
                TurnOver();
                from = end;

                void Add(double to)
                {
                    pieces.Add(new BookPiece(day, index, from, to));
                    left = room - (to - from);
                }
            }
        }
    }

    private static double FirstPart(BookBlock block) => block.Breaks.IsEmpty ? block.Height : block.Breaks[0];
}
