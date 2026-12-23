// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The papers of the diary, and the page of one: its details, its PDF and what
/// was written from it (DESIGN §9). Beside the entries, like the daily log.
/// </summary>
public sealed class PapersViewModel : ViewModelBase, ISources
{
    private readonly IPaperStore _store;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly IPaperOpener _opener;
    private readonly PapersActions _actions;
    private readonly List<Paper> _papers;

    private string _words = "";
    private ImmutableArray<PaperRow> _rows = [];
    private Paper? _selected;
    private Paper? _paperToDelete;
    private string? _problem;

    /// <param name="entries">The diary's own collection, as it changes.</param>
    internal PapersViewModel(
        IPaperStore store,
        IFilePicker files,
        TimeProvider clock,
        IEnumerable<Paper> papers,
        IReadOnlyCollection<Entry> entries,
        IPaperOpener opener,
        PapersActions actions)
    {
        _store = store;
        _files = files;
        _clock = clock;
        _papers = [.. papers.OrderByDescending(paper => paper.AddedAt)];
        _entries = entries;
        _opener = opener;
        _actions = actions;
        ShowRows(select: _papers.FirstOrDefault());
    }

    /// <summary>Every paper, the latest added first.</summary>
    public IReadOnlyList<Paper> All => _papers;

    public bool HasPapers => _papers.Count > 0;

    // The list

    /// <summary>What to find: each word somewhere in the title, authors, journal or year.</summary>
    public string Words
    {
        get => _words;
        set
        {
            if (SetField(ref _words, value ?? ""))
                ShowRows(_selected);
        }
    }

    /// <summary>Replaced as a whole when a paper comes, changes or goes.</summary>
    public ImmutableArray<PaperRow> Rows
    {
        get => _rows;
        private set => SetField(ref _rows, value);
    }

    public PaperRow? SelectedRow
    {
        get => Rows.FirstOrDefault(row => row.Paper == _selected);
        set
        {
            if (value?.Paper != _selected)
                Select(value?.Paper);
        }
    }

    /// <summary>What the page says while no paper is on it.</summary>
    public string EmptyPageText => !HasPapers
        ? "Add what you read, a PDF, its BibTeX or both, and your entries can say which paper they came from."
        : Rows.IsEmpty ? "No paper matches."
        : "Choose a paper to see it here.";

    // The one on the page stays if it is still in the list. Otherwise the
    // first takes its place, so a search shows what it found.
    private void ShowRows(Paper? select)
    {
        var words = Words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); // null: any white space
        Rows = [.. _papers.Select(paper => new PaperRow(paper)).Where(row => row.Matches(words))];
        Select(Rows.Any(row => row.Paper == select) ? select : Rows.FirstOrDefault()?.Paper);
    }

    private void Select(Paper? paper)
    {
        _selected = paper;
        PaperToDelete = null;
        Problem = null;
        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(EmptyPageText));
        NoticeChangedPlace();
        NoticeChangedEntries();
    }

    /// <summary>Puts a paper on the page, whatever was being looked for.</summary>
    internal void Show(Paper paper)
    {
        Words = "";
        Select(paper);
    }

    // The page

    /// <summary>
    /// The entries that came from the paper, in the order of its pages.
    /// </summary>
    public ImmutableArray<PaperEntryRow> EntriesFromIt => _selected is null
        ? []
        : [.. WrittenFrom(_selected)
            .OrderBy(entry => entry.Source!.Page ?? int.MaxValue)
            .ThenBy(entry => entry.CreatedAt)
            .Select(entry => new PaperEntryRow(entry, open: () => _actions.OpenEntry(entry)))];

    public bool HasEntries => !EntriesFromIt.IsEmpty;

    /// <summary>
    /// True until the paper's one question is answered. Answered, it is an
    /// entry like any other, and is offered again only if that is deleted.
    /// </summary>
    public bool OffersQuestion =>
        _selected is not null && !WrittenFrom(_selected).Any(entry => entry.Source!.IsAnswer);

    /// <summary>
    /// The paper's question as an entry asks it. It names the paper, because a
    /// review shows the source only with the answer.
    /// </summary>
    internal static string QuestionAbout(Paper paper) =>
        $"What did “{paper.Title}” show, and do I believe it?";

    /// <summary>Brings the page up to date once the diary's entries changed.</summary>
    internal void NoticeChangedEntries()
    {
        OnPropertyChanged(nameof(EntriesFromIt));
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(OffersQuestion));
    }

    public void WriteFromIt() => _actions.Write(OnThePage, false);

    public void AnswerQuestion() => _actions.Write(OnThePage, true);

    /// <summary>Lists what was written from it in the diary, to practise or export.</summary>
    public void ShowInDiary() => _actions.ShowEntriesFrom(OnThePage);

    private Paper OnThePage =>
        _selected ?? throw new InvalidOperationException("No paper is on the page.");

    private IEnumerable<Entry> WrittenFrom(Paper paper) =>
        _entries.Where(entry => entry.Source?.PaperId == paper.Id);

    // The PDF

    /// <summary>Why the PDF could not be opened, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    /// <summary>Where the paper on the page was left, or null before it was read.</summary>
    public string? PlaceText =>
        _selected is { Pdf: not null } paper && _opener.PlaceIn(paper.Id) is { } place
            ? $"You were on page {place.Page}"
            : null;

    internal void NoticeChangedPlace() => OnPropertyChanged(nameof(PlaceText));

    public async void ReadPdf() => await ReadPdfAsync();

    public async Task ReadPdfAsync() => Problem = await OpenPdfAsync(OnThePage, page: null);

    public async Task<string?> OpenPdfAsync(Paper paper, int? page)
    {
        ArgumentNullException.ThrowIfNull(paper);

        if (FileOf(paper) is not { } file)
            return MissingText(paper);

        await _actions.ReadAsync(paper, file, page);
        return null;
    }

    public async void OpenPdfElsewhere() => await OpenPdfElsewhereAsync();

    public async Task OpenPdfElsewhereAsync() => Problem = await OpenElsewhereAsync(OnThePage);

    /// <summary>
    /// Opens a paper's PDF in the system's own program. Returns why that did
    /// not work, or null.
    /// </summary>
    internal async Task<string?> OpenElsewhereAsync(Paper paper)
    {
        if (FileOf(paper) is not { } file)
            return MissingText(paper);

        return await _files.OpenFileAsync(file)
            ? null
            : $"{paper.Pdf!.Label} couldn't be opened from here. It is {file}.";
    }

    private string? FileOf(Paper paper) => _store.PaperFiles.Find(
        (paper.Pdf ?? throw new InvalidOperationException("The paper has no PDF.")).Name);

    private static string MissingText(Paper paper) =>
        $"{paper.Pdf!.Label} is missing. Its file, {paper.Pdf.Name}, is not in the diary's papers folder. "
        + "You can choose the PDF again with Edit, on the paper's page.";

    /// <summary>Puts a paper on the page, with why its PDF did not open.</summary>
    internal void ShowProblem(Paper paper, string problem)
    {
        Show(paper);
        Problem = problem;
    }

    // Sources

    public SourceNote? NoteOf(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Source is not { } source)
            return null;

        var paper = source.PaperId is { } id ? _papers.Find(paper => paper.Id == id) : null;
        var name = MarkdownReader.FirstLine(paper?.ShortName ?? source.PaperName ?? "");
        return new SourceNote(
            source.Page is { } page ? $"{name}, p. {page}" : name, paper, HasPdf: paper?.Pdf is not null);
    }

    // Adding and changing

    public void Add() => ShowSheet(paper: null);

    public void Edit() => ShowSheet(OnThePage);

    private void ShowSheet(Paper? paper)
    {
        PaperToDelete = null;
        _actions.ShowSheet(new PaperSheetViewModel(
            paper, _store, _files, _clock, saved: NoticeSaved, closed: () => _actions.ShowSheet(null)));
    }

    private void NoticeSaved(Paper paper)
    {
        if (!_papers.Contains(paper))
            _papers.Insert(0, paper);

        // What was just added must be in sight.
        _words = "";
        OnPropertyChanged(nameof(Words));
        NoticeChangedPapers(select: paper);
    }

    /// <summary>
    /// Takes in a paper that came back with an entry, unless it is here.
    /// </summary>
    internal void Take(Paper paper)
    {
        if (_papers.Exists(held => held.Id == paper.Id))
            return;

        _papers.Add(paper);
        _papers.Sort((a, b) => b.AddedAt.CompareTo(a.AddedAt));
        NoticeChangedPapers(select: _selected);
    }

    private void NoticeChangedPapers(Paper? select)
    {
        ShowRows(select);
        OnPropertyChanged(nameof(HasPapers));
        _actions.PapersChanged();
    }

    // Deleting

    /// <summary>
    /// The paper the question is about, or null when none is asked: the answer
    /// deletes exactly this one (ARCHITECTURE).
    /// </summary>
    public Paper? PaperToDelete
    {
        get => _paperToDelete;
        private set
        {
            if (SetField(ref _paperToDelete, value))
                OnPropertyChanged(nameof(IsConfirmingDelete));
        }
    }

    public bool IsConfirmingDelete => PaperToDelete is not null;

    public void AskToDelete() => PaperToDelete = OnThePage;

    public void CancelDelete() => PaperToDelete = null;

    // Bound to the question's Delete button: it only awaits (ARCHITECTURE).
    public async void Delete() => await DeleteAsync();

    public async Task DeleteAsync()
    {
        var paper = PaperToDelete
            ?? throw new InvalidOperationException("No paper is waiting to be deleted.");

        // Cleared before the save, like every answer: a double click finds no
        // question left.
        PaperToDelete = null;

        var entries = WrittenFrom(paper).ToList();
        foreach (var entry in entries)
            entry.SetSource(entry.Source!.WithoutLink(paper.FullName));

        // The one below takes its place on the page, or the one above.
        var index = _papers.IndexOf(paper);
        _papers.RemoveAt(index);
        NoticeChangedPapers(select: _papers.ElementAtOrDefault(Math.Min(index, _papers.Count - 1)));

        await _store.DeletePaperAsync(paper.Id, entries);
    }
}
