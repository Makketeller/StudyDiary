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
/// Reading a paper in the app (DESIGN §9): where in it someone is, what they
/// look for and what they picked to write about. The view draws the pages and
/// turns the mouse into places on them.
/// </summary>
public sealed class ReaderViewModel : ViewModelBase
{
    /// <summary>The steps of the zoom buttons.</summary>
    private static readonly ImmutableArray<double> Zooms =
        [0.25, 0.33, 0.5, 0.67, 0.8, 0.9, 1, 1.1, 1.25, 1.5, 1.75, 2, 2.5, 3, 4, 5];

    private readonly IPaperOpener _opener;
    private readonly string _file;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly ReaderActions _actions;

    private IPdfDocument? _document;
    private string? _problem;
    private bool _isOpening = true;
    private bool _isLocked;
    private string _password = "";
    private string? _passwordProblem;
    private bool _isClosed;
    private ReadingPlace _place;
    private ReadingPlace? _remembered;
    private int? _askedFor;
    private string _typedPage = "";
    private double _shownZoom = 1;
    private string? _saved;
    private string? _hint;

    /// <param name="page">The page to open at, or null for where it was left.</param>
    /// <param name="entries">The diary's own collection, as it changes.</param>
    /// <param name="writing">
    /// The words begun about this paper, which outlast the reader.
    /// </param>
    internal ReaderViewModel(
        Paper paper, string file, int? page, IPaperOpener opener,
        IReadOnlyCollection<Entry> entries, PassageEntryViewModel writing, ReaderActions actions)
    {
        Paper = paper;
        _file = file;
        _opener = opener;
        _entries = entries;
        Writing = writing;
        _actions = actions;

        _remembered = opener.PlaceIn(paper.Id);
        _askedFor = page;
        _place = page is null
            ? _remembered ?? new ReadingPlace(1)
            : new ReadingPlace(page.Value, Zoom: _remembered?.Zoom);
    }

    public Paper Paper { get; }

    /// <summary>The title in one line.</summary>
    public ImmutableArray<TextPiece> Title => MarkdownReader.FirstLine(Paper.Title);

    /// <summary>Where closing it leads, on the button that does.</summary>
    public string BackText => _actions.BackText;

    // Opening and closing

    public IPdfDocument? Document
    {
        get => _document;
        private set
        {
            if (SetField(ref _document, value))
                OnPropertyChanged(nameof(PageCount));
        }
    }

    public bool IsOpening
    {
        get => _isOpening;
        private set => SetField(ref _isOpening, value);
    }

    /// <summary>Why it cannot be read here, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    internal async Task OpenAsync(string? password = null)
    {
        IsLocked = false;
        IsOpening = true;
        var opening = await _opener.OpenAsync(_file, password);
        IsOpening = false;
        switch (opening)
        {
            case PdfOpening.Opened opened when _isClosed:
                opened.Document.Dispose();
                break;

            case PdfOpening.Opened opened:
                // Another PDF may have been chosen since, with fewer pages.
                _place = _place with { Page = Math.Clamp(_place.Page, 1, opened.Document.Pages.Length) };
                Password = "";
                Document = opened.Document;
                AnnounceThePage();
                await ReadOutlineAsync(opened.Document);
                break;

            case PdfOpening.Locked:
                PasswordProblem = password is null ? null : "That isn't its password.";
                Password = "";
                IsLocked = true;
                break;

            case PdfOpening.Refused refused:
                Problem = $"This PDF can't be read here. {refused.Reason}";
                break;
        }
    }

    /// <summary>True while it waits for its password.</summary>
    public bool IsLocked
    {
        get => _isLocked;
        private set => SetField(ref _isLocked, value);
    }

    /// <summary>As it is typed. Used once and kept nowhere (DESIGN §9).</summary>
    public string Password
    {
        get => _password;
        set => SetField(ref _password, value ?? "");
    }

    /// <summary>Said after a wrong one, or null.</summary>
    public string? PasswordProblem
    {
        get => _passwordProblem;
        private set => SetField(ref _passwordProblem, value);
    }

    // Bound to a button: it only awaits (ARCHITECTURE).
    public async void Unlock() => await UnlockAsync();

    public async Task UnlockAsync()
    {
        if (IsLocked && Password.Length > 0)
            await OpenAsync(Password);
    }

    // Bound to a button: it only awaits (ARCHITECTURE).
    public async void OpenElsewhere() => await OpenElsewhereAsync();

    public async Task OpenElsewhereAsync()
    {
        if (await _actions.OpenElsewhereAsync(Paper) is not { } problem)
            return;

        IsLocked = false;
        Problem = problem;
    }

    // Bound to the back button: it only awaits (ARCHITECTURE).
    public async void Close() => await CloseAsync();

    public async Task CloseAsync()
    {
        if (_isClosed)
            return;

        _isClosed = true;
        IsFinding = false;
        Writing.PutAside();
        var remembering = RememberPlaceAsync();
        _actions.Closed();
        Document?.Dispose();
        await remembering;
    }

    // Where in it

    public int PageCount => Document?.Pages.Length ?? 0;

    public int Page => _place.Page;

    /// <summary>
    /// The number in the box beside "Page". It follows the scrolling, and a
    /// typed one is gone to with <see cref="GoToTypedPage"/>.
    /// </summary>
    public string TypedPage
    {
        get => _typedPage;
        set => SetField(ref _typedPage, value ?? "");
    }

    public string PageCountText => $"of {PageCount}";

    /// <summary>Anything but a number only brings back the page it is on.</summary>
    public void GoToTypedPage()
    {
        if (int.TryParse(TypedPage, out var page) && page != Page)
        {
            KeepTheWayBack();
            GoToPage(page);
        }

        TypedPage = $"{Page}";
    }

    /// <summary>Where the window begins. The view follows the scrolling.</summary>
    public ReadingPlace Place
    {
        get => _place;
        set
        {
            var page = Page;
            if (!SetField(ref _place, value))
                return;

            Outline?.Place = value;
            if (Page != _askedFor)
                _askedFor = null;
            if (Page != page)
                AnnounceThePage();
        }
    }

    private void AnnounceThePage()
    {
        Hint = null;
        OnPropertyChanged(nameof(Page));
        OnPropertyChanged(nameof(PageCountText));
        TypedPage = $"{Page}";
        NoticeChangedEntries();
    }

    /// <summary>Asks the view to show a part of a page.</summary>
    internal event Action<int, PageRect?>? Shown;

    /// <summary>Goes to the top of a page, as near as there is one.</summary>
    public void GoToPage(int page) => Shown?.Invoke(Math.Clamp(page, 1, Math.Max(1, PageCount)), null);

    /// <summary>
    /// Keeps the place for the next time, if it changed. Looking a source up
    /// does not lose it: that counts once another page is turned to.
    /// </summary>
    public async Task RememberPlaceAsync()
    {
        if (Document is null || _askedFor is not null || Place == _remembered)
            return;

        _remembered = Place;
        await _opener.RememberAsync(Paper.Id, Place);
    }

    // Links and the table of contents

    // Where someone was before each jump, the latest last.
    private readonly List<ReadingPlace> _back = [];

    private OutlineViewModel? _outline;
    private bool _showsOutline;

    /// <summary>
    /// Asks the view to begin the window at a place, and sideways to have a
    /// point of the page in it unless that is null.
    /// </summary>
    internal event Action<ReadingPlace, double?>? Jumped;

    // From a click, so it only awaits (ARCHITECTURE).
    public async void GoTo(PdfPlace place) => await GoToAsync(place);

    /// <summary>Follows a link inside the paper.</summary>
    public async Task GoToAsync(PdfPlace place)
    {
        ArgumentNullException.ThrowIfNull(place);
        if (Document is not { } document || place.Page < 1 || place.Page > PageCount)
            return;

        try
        {
            // A little above it, so that the heading or the reference does not
            // touch the edge of the window.
            const double Above = 12;
            var point = await document.LocateAsync(place);
            KeepTheWayBack();
            var down = point is { } at
                ? Math.Clamp((at.Y - Above) / SizeOf(place.Page).Height, 0, 1)
                : 0;
            Jumped?.Invoke(Place with { Page = place.Page, Down = down }, point?.X);
        }
        catch (OperationCanceledException)
        {
            // The paper was closed meanwhile.
        }
    }

    private void KeepTheWayBack()
    {
        _back.Add(Place);
        NoticeTheWayBack();
    }

    /// <summary>Whether a jump can be undone.</summary>
    public bool CanGoBack => _back.Count > 0;

    public string GoBackText => _back is [.., var last] ? $"Back to page {last.Page}" : "";

    /// <summary>Back to where the last link was clicked, at the zoom in use.</summary>
    public void GoBack()
    {
        if (_back is not [.., var last])
            return;

        _back.RemoveAt(_back.Count - 1);
        NoticeTheWayBack();
        Jumped?.Invoke(last with { Zoom = Place.Zoom }, null);
    }

    private void NoticeTheWayBack()
    {
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(GoBackText));
    }

    /// <summary>The paper's own table of contents, or null when it has none.</summary>
    public OutlineViewModel? Outline
    {
        get => _outline;
        private set => SetField(ref _outline, value);
    }

    public bool ShowsOutline
    {
        get => _showsOutline;
        private set => SetField(ref _showsOutline, value);
    }

    public void ToggleOutline() => ShowsOutline = !ShowsOutline && Outline is not null;

    private async Task ReadOutlineAsync(IPdfDocument document)
    {
        try
        {
            var outline = new OutlineViewModel(await document.ReadOutlineAsync(), document.Pages, GoTo) { Place = Place };
            if (outline.HasRows)
                Outline = outline;
        }
        catch (OperationCanceledException)
        {
            // Closed before it was read.
        }
    }

    // How large

    /// <summary>The zoom in use, which the view works out while it fits the width.</summary>
    public double ShownZoom
    {
        get => _shownZoom;
        set
        {
            if (SetField(ref _shownZoom, value))
                OnPropertyChanged(nameof(ZoomText));
        }
    }

    public string ZoomText => $"{Math.Round(ShownZoom * 100)}%";

    public bool FitsWidth => Place.Zoom is null;

    public void ZoomIn() => Zoom(Zooms.FirstOrDefault(zoom => zoom > ShownZoom * 1.01, Zooms[^1]));

    public void ZoomOut() => Zoom(Zooms.LastOrDefault(zoom => zoom < ShownZoom * 0.99, Zooms[0]));

    public void FitWidth() => Zoom(null);

    /// <summary>Changes only the zoom. The view keeps the place in sight.</summary>
    public void Zoom(double? zoom)
    {
        Place = Place with { Zoom = zoom is null ? null : Math.Clamp(zoom.Value, Zooms[0], Zooms[^1]) };
        OnPropertyChanged(nameof(FitsWidth));
    }

    // Finding words

    private bool _isFinding;
    private string _words = "";
    private ImmutableArray<FoundWords> _found = [];
    private int _current = -1;
    private bool _isLooking;
    private CancellationTokenSource? _looking;

    public bool IsFinding
    {
        get => _isFinding;
        private set => SetField(ref _isFinding, value);
    }

    public void StartFinding()
    {
        IsFinding = true;
        if (Words.Length > 0 && Found.IsEmpty)
            Look();
    }

    /// <summary>Looks for words from outside, from the page it opened at on.</summary>
    internal void LookFor(string words)
    {
        if (Document is null)
            return;

        IsFinding = true;
        Words = words;
    }

    /// <summary>Nothing stays lit up, and the words stay for the next time.</summary>
    public void StopFinding()
    {
        IsFinding = false;
        _looking?.Cancel();
        SetFound([], -1, isLooking: false);
    }

    public string Words
    {
        get => _words;
        set
        {
            if (SetField(ref _words, value ?? ""))
                Look();
        }
    }

    /// <summary>Everywhere the words are, from the first page on.</summary>
    public ImmutableArray<FoundWords> Found => _found;

    /// <summary>The one gone to last, or null.</summary>
    public FoundWords? Current => _current >= 0 ? _found[_current] : null;

    public bool HasFound => !_found.IsEmpty;

    /// <summary>Such as "2 of 14", or empty while nothing is looked for.</summary>
    public string FoundText =>
        string.IsNullOrWhiteSpace(Words) ? ""
        : HasFound ? $"{_current + 1} of {_found.Length}{(_isLooking ? "…" : "")}"
        : _isLooking ? "Looking…"
        : "Not found";

    private void SetFound(ImmutableArray<FoundWords> found, int current, bool isLooking)
    {
        _found = found;
        _current = current;
        _isLooking = isLooking;
        OnPropertyChanged(nameof(Found));
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(HasFound));
        OnPropertyChanged(nameof(FoundText));
    }

    // Entered from typing, so it only awaits (ARCHITECTURE).
    private async void Look() => await LookAsync();

    /// <summary>
    /// Goes through the pages, from the first. What is found is shown on the
    /// way, since a thesis takes a while.
    /// </summary>
    internal async Task LookAsync()
    {
        _looking?.Cancel();
        if (Document is not { } document || string.IsNullOrWhiteSpace(Words))
        {
            SetFound([], -1, isLooking: false);
            return;
        }

        var looking = _looking = new CancellationTokenSource();
        var words = Words;
        var from = Page;
        SetFound([], -1, isLooking: true);
        try
        {
            for (var page = 1; page <= document.Pages.Length; page++)
            {
                var text = await document.ReadTextAsync(page, looking.Token);
                looking.Token.ThrowIfCancellationRequested();

                var found = text.Find(words);
                if (found.IsEmpty)
                    continue;

                var all = _found.AddRange(found.Select(
                    range => new FoundWords(page, range, text.PlacesOf(range))));
                // The first one from the page being read on.
                var isFirst = _current < 0 && page >= from;
                SetFound(all, isFirst ? _found.Length : _current, isLooking: true);
                if (isFirst)
                    ShowCurrent();
            }

            var none = _current < 0 && HasFound;
            SetFound(_found, none ? 0 : _current, isLooking: false);
            if (none)
                ShowCurrent();
        }
        catch (OperationCanceledException)
        {
            // Other words are looked for by now, or the paper is closed.
        }
    }

    public void FindNext() => Step(1);

    public void FindPrevious() => Step(-1);

    // Round from the last to the first.
    private void Step(int by)
    {
        if (!HasFound)
            return;

        SetFound(_found, (Math.Max(_current, 0) + by + _found.Length) % _found.Length, _isLooking);
        ShowCurrent();
    }

    private void ShowCurrent()
    {
        if (Current is { Places: [var first, ..] } current)
            Shown?.Invoke(current.Page, first);
    }

    // Picking something to write about

    // Room around a picture, so that no letter touches its edge.
    private const double Margin = 4;

    // Counts what is picked, since a paragraph may take the text of other pages.
    private int _picking;

    /// <summary>The entry being written beside the page.</summary>
    public PassageEntryViewModel Writing { get; }

    /// <summary>Said once an entry is saved, until the next is begun.</summary>
    public string? Saved
    {
        get => _saved;
        private set => SetField(ref _saved, value);
    }

    /// <summary>What to do instead when a click could not work, or null.</summary>
    public string? Hint
    {
        get => _hint;
        private set => SetField(ref _hint, value);
    }

    /// <summary>
    /// A click beside every letter. On most pages it says nothing, but a
    /// scanned page has no letters at all, and that cannot be seen.
    /// </summary>
    public void ClickBesideText(PageText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!text.HasText)
            Hint = "This page is a picture, so it has no text to click. Drag a box around what you want to keep.";
    }

    // Entered from a click, so it only awaits (ARCHITECTURE).
    public async void PickAround(int page, PageText text, int letter) => await PickAroundAsync(page, text, letter);

    /// <summary>
    /// What a letter is a part of: a formula on lines of its own, as a picture,
    /// or a whole paragraph, also where that goes on in another column or on
    /// another page.
    /// </summary>
    public async Task PickAroundAsync(int page, PageText text, int letter)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (Document is not { } document)
            return;

        var picking = ++_picking;
        if (text.FormulaAt(letter) is { } formula)
        {
            PickArea(page, formula.Grow(Margin));
            return;
        }

        try
        {
            var parts = await new WholeParagraph(PageCount, on => document.ReadTextAsync(on)).FindAsync(page, text, letter);
            // Something else may be picked by now.
            if (picking == _picking)
                PickText(parts);
        }
        catch (OperationCanceledException)
        {
            // The paper was closed meanwhile.
        }
    }

    public void PickText(int page, PageText text, TextRange range)
    {
        ArgumentNullException.ThrowIfNull(text);
        PickText([new(page, text, range)]);
    }

    private void PickText(ImmutableArray<ParagraphPart> parts)
    {
        var words = WholeParagraph.Read(parts);
        if (words.Length == 0)
            return;

        var marks = ImmutableArray.CreateBuilder<PagePart>();
        var areas = ImmutableArray.CreateBuilder<PagePart>();
        foreach (var (page, text, range) in parts)
        {
            var places = text.PlacesOf(range);
            if (text.AreaOf(range) is not { } area)
                continue;

            area = places.Aggregate(area, (whole, mark) => whole.Union(mark));
            marks.AddRange(places.Select(place => new PagePart(page, place)));
            areas.Add(new(page, area.Grow(Margin).Within(SizeOf(page))));
        }

        if (areas.Count > 0)
            Pick(new Passage(areas[0].Page, marks.ToImmutable(), areas.ToImmutable(), words));
    }

    /// <summary>A part of the page as a picture: a figure or an equation.</summary>
    public void PickArea(int page, PageRect area)
    {
        area = area.Within(SizeOf(page));
        // Less is a slip of the hand.
        if (area.Width >= 6 && area.Height >= 6)
            Pick(new Passage(page, [new(page, area)], [new(page, area)], Text: null));
    }

    private PageSize SizeOf(int page) => Document!.Pages[page - 1];

    private void Pick(Passage passage)
    {
        var document = Document!;
        _picking++;
        Saved = null;
        Hint = null;
        Writing.TakeUp(passage, () => document.CutOutAsync(passage.Areas));
    }

    /// <summary>Told by the diary of an entry written here.</summary>
    internal void NoticeSaved(string message)
    {
        Saved = message;
        NoticeChangedEntries();
    }

    /// <summary>The entries written from the page in view.</summary>
    public ImmutableArray<PaperEntryRow> EntriesFromThisPage =>
    [
        .. _entries.Where(entry => entry.Source?.PaperId == Paper.Id && entry.Source.Page == Page)
            .OrderBy(entry => entry.CreatedAt)
            .Select(entry => new PaperEntryRow(entry, open: () => _actions.OpenEntry(entry))),
    ];

    public bool HasEntries => !EntriesFromThisPage.IsEmpty;

    /// <summary>False in a session, which an entry's page would end.</summary>
    public bool CanOpenEntries => _actions.CanOpenEntries;

    private void NoticeChangedEntries()
    {
        OnPropertyChanged(nameof(EntriesFromThisPage));
        OnPropertyChanged(nameof(HasEntries));
    }
}
