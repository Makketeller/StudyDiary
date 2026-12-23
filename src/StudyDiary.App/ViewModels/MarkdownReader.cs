// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Collections.Immutable;
using Markdig;
using Markdig.Extensions.AutoLinks;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Reads an entry's title or body as markdown (DESIGN §9). With
/// <see cref="FormulaMarkdown"/> the only class that names Markdig: it turns
/// what the library found into <see cref="TextBlockPart"/>s.
/// Whatever is not drawn as something else is shown as it was typed, so no
/// word of an entry can go missing.
/// </summary>
public static class MarkdownReader
{
    // Precise locations are what lets a piece be shown as it was typed.
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePreciseSourceLocation()
        .UseAutoLinks(new AutoLinkOptions { UseHttpsForWWWLinks = true })
        .DisableHtml()
        .UseFormulas()
        .Build();

    public static ImmutableArray<TextBlockPart> Read(string body)
    {
        ArgumentNullException.ThrowIfNull(body);

        MarkdownDocument document;
        try
        {
            document = Markdown.Parse(body, Pipeline);
        }
        catch (ArgumentException)
        {
            // Markdig refuses text nested hundreds deep. It is still an entry.
            return [new ProsePart([new TextPiece(body)])];
        }

        return new Reading(body).Parts(document);
    }

    /// <summary>Where the formulas are, from first to last.</summary>
    public static IEnumerable<FormulaPlace> FormulasIn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        MarkdownDocument document;
        try
        {
            document = Markdown.Parse(text, Pipeline);
        }
        catch (ArgumentException)
        {
            return [];
        }

        return document.Descendants().Select(PlaceOf).OfType<FormulaPlace>();

        FormulaPlace? PlaceOf(MarkdownObject part)
        {
            switch (part)
            {
                case FormulaMarkdown.Within formula:
                    var open = formula.Span.Start;
                    var close = open + formula.Typed.Length;
                    var marks = formula.Typed.StartsWith("$$", StringComparison.Ordinal) ? 2 : 1;
                    return new(open, open + marks, close - marks, close);

                case FormulaMarkdown.OnItsOwn { IsWhole: true } formula:
                    var first = text.IndexOf("$$", formula.Span.Start, StringComparison.Ordinal);
                    var last = text.LastIndexOf("$$", formula.Span.End, StringComparison.Ordinal);
                    return new(first, first + 2, last, last + 2);

                default:
                    return null;
            }
        }
    }

    /// <summary>
    /// Where the diary's own images are, from first to last. One whose name
    /// stands elsewhere in the text, as markdown allows, is not among them.
    /// </summary>
    public static IEnumerable<ImagePlace> ImagesIn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        MarkdownDocument document;
        try
        {
            document = Markdown.Parse(text, Pipeline);
        }
        catch (ArgumentException)
        {
            return [];
        }

        return document.Descendants<LinkInline>()
            .Where(link => link.IsImage && AttachmentName.IsOne(link.Url)
                && link.Reference is null && text[link.Span.End] == ')')
            .OrderBy(link => link.Span.Start)
            .Select(link => new ImagePlace(link.Url!, link.UrlSpan.End + 1, link.Span.End));
    }

    /// <summary>The images of which review covers a part, wherever they stand in the text.</summary>
    public static IEnumerable<ImagePart> FiguresWithHiddenParts(string text) =>
        Read(text).SelectMany(WithPartsInside).OfType<ImagePart>().Where(image => image.Hidden.Length > 0);

    /// <summary>Whether a text has anything in it but figures of which review covers a part.</summary>
    public static bool HasMoreThanHiddenParts(string text) =>
        Read(text).SelectMany(WithPartsInside).Any(part => part switch
        {
            ImagePart image => image.Hidden.Length == 0,
            ProsePart prose => !string.IsNullOrWhiteSpace(PlainText(prose)),
            _ => true,
        });

    /// <summary>
    /// The lines that have words on them, without the marks: what the diary's
    /// list shows of an entry. Images are named only when there are no words.
    /// </summary>
    public static IEnumerable<string> PlainLines(string body)
    {
        var parts = Read(body).SelectMany(WithPartsInside).ToList();
        var lines = parts.Select(PlainText)
            .SelectMany(text => text.Split(
                '\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .ToList();

        return lines.Count > 0 ? lines : parts.OfType<ImagePart>().Select(image => image.Label);
    }

    /// <summary>
    /// Everything there is to read in a text, without the marks: what a search
    /// goes through. Images are there by name.
    /// </summary>
    public static string PlainWords(string body) => string.Join('\n', Read(body)
        .SelectMany(WithPartsInside)
        .Select(part => part is ImagePart image ? image.Label : PlainText(part))
        .Where(text => text.Length > 0));

    /// <summary>
    /// The first line of a text in plain words, for a list. A text that is
    /// only marks, such as "---", has none and is given as typed.
    /// </summary>
    public static string FirstLine(string body) => PlainLines(body).FirstOrDefault() ?? body.Trim();

    private static IEnumerable<TextBlockPart> WithPartsInside(TextBlockPart part) => part switch
    {
        ListPart list => list.Items.SelectMany(item => item.Parts).SelectMany(WithPartsInside),
        QuotePart quote => quote.Parts.SelectMany(WithPartsInside),
        _ => [part],
    };

    private static string PlainText(TextBlockPart part) => part switch
    {
        ProsePart prose => PlainText(prose.Pieces),
        HeadingPart heading => PlainText(heading.Pieces),
        CodePart code => code.Code,
        FormulaPart formula => formula.Latex,
        _ => "",
    };

    private static string PlainText(ImmutableArray<TextPiece> pieces) =>
        string.Concat(pieces.Select(piece => piece.Text));

    // One reading of one body, which it keeps to show parts of it as typed.
    private sealed class Reading(string body)
    {
        public ImmutableArray<TextBlockPart> Parts(ContainerBlock container)
        {
            var parts = ImmutableArray.CreateBuilder<TextBlockPart>();

            foreach (var part in InOrder(container).SelectMany(Parts))
            {
                if (part is ProsePart next && parts.Count > 0 && parts[^1] is ProsePart before)
                    parts[^1] = new ProsePart([.. before.Pieces, new TextPiece("\n\n"), .. next.Pieces]);
                else
                    parts.Add(part);
            }

            return parts.ToImmutable();
        }

        // Markdig gathers lines such as "[1]: https://…" in one group, away
        // from where they stand.
        private static IEnumerable<Block> InOrder(ContainerBlock container) =>
            container
                .SelectMany(block => block is LinkReferenceDefinitionGroup group ? group.AsEnumerable() : [block])
                .OrderBy(block => block.Span.Start);

        // One part, or several when there are images among the words.
        private IEnumerable<TextBlockPart> Parts(Block block) => block switch
        {
            HeadingBlock heading => Parts(heading.Inline, words => new HeadingPart(heading.Level, words)),
            ParagraphBlock paragraph => Parts(paragraph.Inline, words => new ProsePart(words)),
            ListBlock list => [new ListPart([.. list.OfType<ListItemBlock>().Select(item => Item(list, item))])],
            QuoteBlock quote => [new QuotePart(Parts(quote))],
            FormulaMarkdown.OnItsOwn { IsWhole: true } formula => [new FormulaPart(formula.Latex.ToString().Trim(), AsTyped(formula))],
            CodeBlock code => [new CodePart(
                code.Lines.ToString().ReplaceLineEndings("\n"),
                code is FencedCodeBlock { Info: { Length: > 0 } language } ? language : null)],
            ThematicBreakBlock => [new RulePart()],
            _ => [new ProsePart([new TextPiece(AsTyped(block))])],
        };

        private ListItemPart Item(ListBlock list, ListItemBlock item) =>
            new(list.IsOrdered ? $"{item.Order}{list.OrderedDelimiter}" : "•", Parts(item));

        // An image stands on its own, so the words around it are cut there.
        private List<TextBlockPart> Parts(
            ContainerInline? words, Func<ImmutableArray<TextPiece>, TextBlockPart> around)
        {
            var parts = new List<TextBlockPart>();
            var pieces = ImmutableArray.CreateBuilder<TextPiece>();
            if (words is not null)
                Add(words, TextStyle.Plain, address: null);

            if (parts.Count == 0)
                return [around(pieces.ToImmutable())];

            EndWords();
            return parts;

            void EndWords()
            {
                // The line breaks beside an image are the image's own.
                var trimmed = Trimmed(pieces);
                if (trimmed.Length > 0)
                    parts.Add(around(trimmed));
                pieces.Clear();
            }

            void Add(ContainerInline container, TextStyle style, Uri? address)
            {
                foreach (var inline in container)
                {
                    switch (inline)
                    {
                        case LiteralInline literal:
                            AddText(literal.Content.ToString(), style, address);
                            break;

                        // Also a single one, which markdown would make a
                        // space: entries older than markdown count on it.
                        case LineBreakInline:
                            AddText("\n", style, address);
                            break;

                        case CodeInline code:
                            AddText(code.Content, style | TextStyle.Code, address);
                            break;

                        case FormulaMarkdown.Within formula:
                            pieces.Add(new TextPiece(formula.Typed, style, address, formula.Latex));
                            break;

                        case HtmlEntityInline entity:
                            AddText(entity.Transcoded.ToString(), style, address);
                            break;

                        case EmphasisInline emphasis:
                            Add(emphasis, style | (emphasis.DelimiterCount == 2 ? TextStyle.Bold : TextStyle.Italic), address);
                            break;

                        case AutolinkInline auto when WebAddress.Read(auto.Url) is { } to:
                            AddText(auto.Url, style, to);
                            break;

                        case LinkInline { IsImage: true } image when AttachmentName.IsOne(image.Url):
                            EndWords();
                            parts.Add(new ImagePart(image.Url!, LabelOf(image)) { Hidden = HiddenPartsText.Read(image.Title) });
                            break;

                        case LinkInline { IsImage: false, FirstChild: not null } link when WebAddress.Read(link.Url) is { } to:
                            Add(link, style, to);
                            break;

                        // Half a link is still one when that half is the
                        // address: "[](address)" and "[address]()".
                        case LinkInline { IsImage: false } link when HalfOf(link) is var half && WebAddress.Read(half) is { } to:
                            AddText(half, style, to);
                            break;

                        case ContainerInline other and not LinkInline:
                            Add(other, style, address);
                            break;

                        // An image from elsewhere, a link to nowhere, and
                        // whatever comes.
                        default:
                            AddText(AsTyped(inline), style, address);
                            break;
                    }
                }
            }

            // Pieces that look the same are one, so a line is not cut into
            // more of them than it has styles.
            void AddText(string text, TextStyle style, Uri? address)
            {
                if (pieces.Count > 0 && pieces[^1] is { Latex: null } last && last.Style == style && last.Address == address)
                    pieces[^1] = last with { Text = last.Text + text };
                else
                    pieces.Add(new TextPiece(text, style, address));
            }
        }

        private static ImmutableArray<TextPiece> Trimmed(IEnumerable<TextPiece> pieces)
        {
            var words = pieces.ToList();
            while (words.Count > 0 && words[0].Text.TrimStart() is var start && start != words[0].Text)
            {
                words[0] = words[0] with { Text = start };
                if (start == "")
                    words.RemoveAt(0);
            }

            while (words.Count > 0 && words[^1].Text.TrimEnd() is var end && end != words[^1].Text)
            {
                words[^1] = words[^1] with { Text = end };
                if (end == "")
                    words.RemoveAt(words.Count - 1);
            }

            return [.. words];
        }

        private static string LabelOf(LinkInline image)
        {
            var label = string.Concat(image.Descendants().Select(part => part switch
            {
                LiteralInline literal => literal.Content.ToString(),
                CodeInline code => code.Content,
                FormulaMarkdown.Within formula => formula.Typed,
                HtmlEntityInline entity => entity.Transcoded.ToString(),
                LineBreakInline => " ",
                _ => "",
            }));

            return string.IsNullOrWhiteSpace(label) ? "Image" : label.Trim();
        }

        private string HalfOf(LinkInline link)
        {
            if (link.FirstChild is null)
                return link.Url ?? "";

            var typed = AsTyped(link);
            return string.IsNullOrWhiteSpace(link.Url) ? typed[1..typed.LastIndexOf(']')] : "";
        }

        private string AsTyped(MarkdownObject part) =>
            part.Span.IsEmpty ? "" : body.Substring(part.Span.Start, part.Span.Length).ReplaceLineEndings("\n");
    }
}
