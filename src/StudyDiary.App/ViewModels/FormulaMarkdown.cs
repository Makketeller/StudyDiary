// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Text;
using Markdig;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Teaches Markdig what a formula is: "$…$" within a line and "$$…$$" on lines
/// of its own (DESIGN §9). Markdig's own extension is not used, because it lets
/// a "$$" that was never closed take the rest of the entry with it, and does
/// not know "the $n$th" or a "$$" with the formula beginning on the same line.
/// </summary>
internal static class FormulaMarkdown
{
    public static MarkdownPipelineBuilder UseFormulas(this MarkdownPipelineBuilder builder)
    {
        builder.BlockParsers.Insert(0, new BlockReader());
        builder.InlineParsers.Insert(0, new InlineReader());
        return builder;
    }

    /// <summary>A formula within a line. Two dollar signs also work there.</summary>
    /// <param name="typed">As it was written, dollar signs included.</param>
    public sealed class Within(string latex, string typed) : LeafInline
    {
        public string Latex { get; } = latex;
        public string Typed { get; } = typed;
    }

    /// <summary>A formula on lines of its own.</summary>
    public sealed class OnItsOwn(BlockParser parser) : LeafBlock(parser)
    {
        public StringBuilder Latex { get; } = new();

        /// <summary>False when the list or quote it is in ended before it did.</summary>
        public bool IsWhole { get; set; }
    }

    private sealed class InlineReader : InlineParser
    {
        public InlineReader() => OpeningCharacters = ['$'];

        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            var (text, start) = (slice.Text, slice.Start);
            if (slice.PeekCharExtra(-1) == '$')
                return false;

            var marks = slice.PeekChar(1) == '$' ? 2 : 1;
            var from = start + marks;
            var to = from;
            while (to <= slice.End && text[to] is not ('$' or '\n' or '\r'))
                to += text[to] == '\\' ? 2 : 1;

            var after = to + marks;
            if (after > slice.End + 1 || text[to] != '$' || text[after - 1] != '$')
                return false;

            var latex = text[from..to];
            var next = after <= slice.End ? text[after] : ' ';
            if (string.IsNullOrWhiteSpace(latex) || next == '$')
                return false;

            // So that "$5 and $6" stays an amount of money.
            if (marks == 1 && (char.IsWhiteSpace(latex[0]) || char.IsWhiteSpace(latex[^1]) || char.IsAsciiDigit(next)))
                return false;

            var place = processor.GetSourcePosition(start);
            processor.Inline = new Within(latex.Trim(), text[start..after])
            {
                Span = new SourceSpan(place, place + after - start - 1),
            };
            slice.Start = after;
            return true;
        }
    }

    private sealed class BlockReader : BlockParser
    {
        private const string Mark = "$$";

        public BlockReader() => OpeningCharacters = ['$'];

        public override BlockState TryOpen(BlockProcessor processor)
        {
            var line = processor.Line;
            if (processor.IsCodeIndent || !line.Match(Mark) || !IsClosedLater(line.Text, line.Start + Mark.Length))
                return BlockState.None;

            var formula = new OnItsOwn(this)
            {
                Column = processor.Column,
                Span = new SourceSpan(processor.Start, line.End),
            };
            processor.NewBlocks.Push(formula);

            line.Start += Mark.Length;
            return Take(formula, line);
        }

        public override BlockState TryContinue(BlockProcessor processor, Block block) =>
            processor.IsBlankLine ? BlockState.Break : Take((OnItsOwn)block, processor.Line);

        private static BlockState Take(OnItsOwn formula, StringSlice line)
        {
            formula.Span.End = line.End;

            var words = line.ToString().TrimEnd();
            formula.IsWhole = words.EndsWith(Mark, StringComparison.Ordinal);
            formula.Latex.Append(formula.IsWhole ? words[..^Mark.Length] : words + "\n");
            return formula.IsWhole ? BlockState.BreakDiscard : BlockState.ContinueDiscard;
        }

        // Looked for before anything is taken: a formula being typed must not
        // take the rest of the entry with it. As in LaTeX, an empty line ends
        // one, and its last "$$" is the last thing on its line.
        private static bool IsClosedLater(string text, int from)
        {
            var close = text.IndexOf(Mark, from, StringComparison.Ordinal);
            if (close < 0 || string.IsNullOrWhiteSpace(text[from..close]))
                return false;

            var lines = text[from..close].Split('\n');
            var endOfLine = text.IndexOf('\n', close);
            var after = text[(close + Mark.Length)..(endOfLine < 0 ? text.Length : endOfLine)];

            // The ">" of a quote stands on its empty lines too. What comes
            // before the first line break or after the last may be empty.
            return string.IsNullOrWhiteSpace(after)
                && !lines.Skip(1).SkipLast(1).Any(line => line.Trim(' ', '\t', '\r', '>') == "");
        }
    }
}
