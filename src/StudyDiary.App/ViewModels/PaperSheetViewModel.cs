// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Adding a paper, or changing one: its PDF, its BibTeX or both, and a title
/// (DESIGN §9). The title follows the BibTeX until the user writes their own.
/// Nothing is kept before it is saved.
/// </summary>
public sealed class PaperSheetViewModel : ViewModelBase
{
    private readonly Paper? _paper;
    private readonly IPaperStore _store;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly Action<Paper> _saved;
    private readonly Action _closed;

    private string _title;
    private string _bibTeX;
    private BibTeXReference? _reference;
    private PdfFile? _keptPdf;
    private PickedPdf? _pickedPdf;
    private string? _problem;
    private bool _isSaving;
    private bool _isCancelled;

    /// <param name="paper">The one to change, or null to add one.</param>
    internal PaperSheetViewModel(
        Paper? paper, IPaperStore store, IFilePicker files, TimeProvider clock,
        Action<Paper> saved, Action closed)
    {
        _paper = paper;
        _store = store;
        _files = files;
        _clock = clock;
        _saved = saved;
        _closed = closed;

        _title = paper?.Title ?? "";
        _bibTeX = paper?.BibTeX ?? "";
        _reference = paper?.Reference;
        _keptPdf = paper?.Pdf;
    }

    public string Heading => _paper is null ? "Add a paper or PDF" : "Edit paper";

    public string SaveText => _paper is null ? "Add" : "Save";

    // The PDF

    /// <summary>What the PDF's file is called, or null for none.</summary>
    public string? PdfLabel => _pickedPdf?.Label ?? _keptPdf?.Label;

    public bool HasPdf => PdfLabel is not null;

    public async void ChoosePdf() => await ChoosePdfAsync();

    public async Task ChoosePdfAsync()
    {
        if (await _files.ChoosePdfAsync() is not { } picked)
            return;

        _pickedPdf = picked;
        AnnouncePdf();
    }

    public void RemovePdf()
    {
        _pickedPdf = null;
        _keptPdf = null;
        AnnouncePdf();
    }

    private void AnnouncePdf()
    {
        Problem = null;
        OnPropertyChanged(nameof(PdfLabel));
        OnPropertyChanged(nameof(HasPdf));
    }

    // The words

    public string BibTeX
    {
        get => _bibTeX;
        set
        {
            if (!SetField(ref _bibTeX, value ?? ""))
                return;

            var followed = Title == "" || Title == _reference?.Title;
            _reference = BibTeXReference.Read(BibTeX);
            if (followed)
                Title = _reference?.Title ?? "";

            OnPropertyChanged(nameof(About));
            OnPropertyChanged(nameof(IsBibTeXUnreadable));
        }
    }

    /// <summary>Authors, journal and year as read, or empty.</summary>
    public string About => PaperText.Full(_reference);

    /// <summary>
    /// True for a text with no reference in it. It is kept all the same, since
    /// it may be this app that cannot read it.
    /// </summary>
    public bool IsBibTeXUnreadable => _reference is null && !string.IsNullOrWhiteSpace(BibTeX);

    public string Title
    {
        get => _title;
        set
        {
            if (SetField(ref _title, value ?? ""))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    // Saving

    public bool CanSave => !string.IsNullOrWhiteSpace(Title) && !_isSaving;

    /// <summary>Why the PDF could not be kept or the paper not be saved, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    public async Task SaveAsync()
    {
        if (_isSaving)
            return;

        // The PDF first: without it the sheet stays open to say so.
        if (_pickedPdf is { } picked)
        {
            SetSaving(true);
            var name = await KeepAsync(picked);
            SetSaving(false);
            if (name is null || _isCancelled)
                return;

            _keptPdf = new PdfFile(name, picked.Label);
            _pickedPdf = null;
        }

        var title = Title.Trim();
        var bibTeX = string.IsNullOrWhiteSpace(BibTeX) ? null : BibTeX.Trim();
        // A new one, or the paper as it will be: a copy, as for an entry.
        var paper = _paper is null
            ? Paper.Create(title, bibTeX, _keptPdf, _clock.GetLocalNow())
            : new Paper(_paper.Id, title, bibTeX, _keptPdf, _paper.AddedAt);

        SetSaving(true);
        try
        {
            await (_paper is null ? _store.AddPaperAsync(paper) : _store.UpdatePaperAsync(paper));
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = OutsideFailure.NotSaved(e);
            return;
        }
        finally
        {
            SetSaving(false);
        }

        _paper?.Edit(title, bibTeX, _keptPdf);
        if (!_isCancelled)
            _closed();
        _saved(_paper ?? paper);
    }

    /// <summary>True when something was chosen or written that <see cref="Cancel"/> throws away.</summary>
    public bool CancelLosesWords =>
        _pickedPdf is not null || _keptPdf != _paper?.Pdf
        || Title != (_paper?.Title ?? "") || BibTeX != (_paper?.BibTeX ?? "");

    // Also while a large PDF is still being copied.
    public void Cancel()
    {
        _isCancelled = true;
        _closed();
    }

    // On another thread: a book from a slow stick must not freeze the window.
    private async Task<string?> KeepAsync(PickedPdf picked)
    {
        try
        {
            await using var content = await picked.OpenAsync();
            var name = await Task.Run(() => _store.PaperFiles.AddAsync(content));
            Problem = name is null ? $"{picked.Label} is not a PDF." : null;
            return name;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"{picked.Label} couldn't be added. {e.Message}";
            return null;
        }
    }

    private void SetSaving(bool isSaving)
    {
        _isSaving = isSaving;
        OnPropertyChanged(nameof(CanSave));
    }
}
