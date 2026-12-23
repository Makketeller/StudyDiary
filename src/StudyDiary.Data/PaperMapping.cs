// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using System.Text.Json;

namespace StudyDiary.Data;

/// <summary>
/// Copies papers, and the sources that name them, between the Domain shape and
/// the file shape, under the same rules as <see cref="EntryMapping"/>.
/// </summary>
internal static class PaperMapping
{
    public static PaperDto ToDto(Paper paper) => new()
    {
        Id = paper.Id,
        Title = paper.Title,
        BibTeX = paper.BibTeX,
        Pdf = paper.Pdf is { } pdf ? new() { File = pdf.Name, Label = pdf.Label } : null,
        AddedAt = paper.AddedAt,
    };

    public static SourceDto? ToDto(Source? source) => source is null ? null : new()
    {
        PaperId = source.PaperId,
        PaperName = source.PaperName,
        Page = source.Page,
        IsAnswer = source.IsAnswer,
    };

    /// <exception cref="ArgumentException">No such source can be.</exception>
    public static Source? ToSource(SourceDto? dto) => dto switch
    {
        null => null,
        { PaperId: { } id, PaperName: null } => Source.From(id, dto.Page, dto.IsAnswer),
        { PaperId: null, PaperName: { } name } => Source.FromDeleted(name, dto.Page, dto.IsAnswer),
        _ => throw new ArgumentException("A source has either a paper's id or its name."),
    };

    /// <summary>
    /// Every paper in the file, or a <see cref="JsonException"/> if any of them
    /// is impossible: refused by the Domain, null, or sharing an id with an
    /// earlier one. Nothing is skipped (DESIGN §7).
    /// </summary>
    public static IReadOnlyList<Paper> ToPapers(IReadOnlyList<PaperDto> dtos)
    {
        var papers = new List<Paper>(dtos.Count);
        var ids = new HashSet<Guid>();

        for (var i = 0; i < dtos.Count; i++)
        {
            var path = $"$.papers[{i}]";
            var dto = dtos[i] ?? throw Damaged(path, "The paper is null.");
            var paper = ToPaper(dto, path);

            if (!ids.Add(paper.Id))
                throw Damaged(path, $"Paper {paper.Id} appears more than once.");

            papers.Add(paper);
        }

        return papers;
    }

    /// <summary>
    /// Refuses a source that names a paper the file does not hold. The app
    /// never writes one, so something was removed by hand.
    /// </summary>
    public static void RequirePapersOf(IReadOnlyList<EntryDto> entries, IReadOnlyList<PaperDto> papers)
    {
        var ids = papers.Select(paper => paper.Id).ToHashSet();

        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].Source?.PaperId is { } id && !ids.Contains(id))
                throw Damaged(
                    $"$.entries[{i}].source", $"Entry {entries[i].Id} names paper {id}, which is not in the file.");
        }
    }

    // ArgumentException and nothing wider, as for an entry (ARCHITECTURE).
    private static Paper ToPaper(PaperDto dto, string path)
    {
        try
        {
            // The name is joined to a folder's path, so it is checked here for
            // everyone who does that.
            if (dto.Pdf is { } pdf && !PaperFolder.IsName(pdf.File))
                throw new ArgumentException($"'{pdf.File}' is not a name the app gives a PDF.");

            return new Paper(
                dto.Id,
                dto.Title,
                dto.BibTeX,
                dto.Pdf is null ? null : new PdfFile(dto.Pdf.File, dto.Pdf.Label),
                dto.AddedAt);
        }
        catch (ArgumentException e)
        {
            throw Damaged(path, $"Paper {dto.Id} is invalid: {e.Message}", e);
        }
    }

    private static JsonException Damaged(string path, string message, Exception? inner = null) =>
        new(message, path, lineNumber: null, bytePositionInLine: null, inner);
}
