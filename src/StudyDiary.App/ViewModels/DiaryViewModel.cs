// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The open diary: its entries, newest first. Made only by
/// <see cref="LoadAsync"/>, so no half-loaded diary can exist.
/// </summary>
public sealed class DiaryViewModel : ViewModelBase
{
    private readonly IDiaryStore _store;
    private readonly TimeProvider _clock;
    private readonly IReviewScheduler _scheduler;
    private readonly LeitnerLadder _ladder;
    private readonly Random _random;
    private readonly IDiaryKeeper _keeper;
    private readonly IFilePicker _files;
    private readonly IThemeKeeper _themes;
    private readonly IPaperOpener _opener;
    private readonly IQuickCapture _quickCapture;
    private readonly ISessionSize _sessionSize;
    private readonly IGuideKeeper _guides;
    private readonly NewEntryViewModel _newEntry;

    // The sheets begun on a paper's page, which keep their words too. One for
    // each paper and for its question.
    private readonly Dictionary<(Guid Paper, bool IsAnswer), NewEntryViewModel> _fromPapers = [];

    // The words begun beside a paper's pages, which outlast the reader.
    private readonly Dictionary<Guid, PassageEntryViewModel> _besidePapers = [];

    private ObservableCollection<EntryRow> _rows = [];
    private DateOnly _today;
    private Entry? _selectedEntry;
    private Entry? _entryFromLookBack;
    private Entry? _entryFromTheLog;
    private Entry? _entryToDelete;
    private Place _place;
    private SessionViewModel? _session;
    private ReaderViewModel? _reader;
    private readonly WritingPanels _panels;
    private WritingViewModel? _writing;
    private PracticeStartViewModel? _practiceStart;
    private PaperSheetViewModel? _paperSheet;
    private TaggingViewModel? _tagging;
    private SourcingViewModel? _sourcing;
    private YourDataViewModel? _yourData;
    private bool _isOutOfUse;
    private SettingsViewModel? _settings;
    private string? _captureKeys;
    private string? _notice;

    private DiaryViewModel(
        IDiaryStore store,
        TimeProvider clock,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        Random random,
        IDiaryKeeper keeper,
        IFilePicker files,
        IThemeKeeper themes,
        IPaperOpener opener,
        IShownDays shownDays,
        IQuickCapture quickCapture,
        ISessionSize sessionSize,
        IGuideKeeper guides,
        string? notice,
        IAppMenu? appMenu,
        IProgramPlace? programPlace,
        IScreenshots? screenshots,
        IZoomKeeper? zooms,
        IEnumerable<Entry> newestFirst,
        IEnumerable<DayLog> logPosts,
        IEnumerable<Paper> papers)
    {
        _store = store;
        _clock = clock;
        _scheduler = scheduler;
        _ladder = ladder;
        _random = random;
        _keeper = keeper;
        _files = files;
        _themes = themes;
        _opener = opener;
        _quickCapture = quickCapture;
        _sessionSize = sessionSize;
        _guides = guides;
        _notice = notice;
        _panels = new WritingPanels(screenshots, zooms);
        PageZoom = new ZoomViewModel("page", zooms);
        AutomaticBackup = new AutomaticBackupViewModel(keeper, files, clock);
        _today = Today();
        Entries = new ObservableCollection<Entry>(newestFirst);
        Papers = new PapersViewModel(
            store, files, clock, papers, Entries, opener,
            new PapersActions(
                ShowSheet: sheet => PaperSheet = sheet,
                OpenEntry,
                Write: WriteFrom,
                ShowEntriesFrom,
                ReadAsync,
                PapersChanged: NoticeChangedPapers));
        _newEntry = new NewEntryViewModel(
            store, files, clock, new SourcePickerViewModel(Papers.All, source: null), _panels,
            added: ShowNewEntry, closed: () => Writing = null);
        DailyLog = new DailyLogViewModel(
            store, store.Attachments, files, clock, _panels, logPosts, Entries,
            write: sheet => Writing = sheet, openEntry: OpenFromTheLog);
        Search = new SearchViewModel(
            Entries, DailyLog, Papers, new PaperTexts(store, opener),
            new SearchActions(OpenEntry, OpenDay, OpenPaper, ReadWhatWasFoundAsync));
        LookBack = new LookBackViewModel(
            store, clock, ladder, random, shownDays, Entries, DailyLog, OpenFromLookBack);
        // A tag clicked beside the log or a paper asks for entries.
        Filter = new FilterViewModel(clock, changed: () =>
        {
            GoTo(Place.Entries);
            ShowWhatMatches();
        });
        Filter.OfferPapers(Papers.All);
        ShowWhatMatches();
        Entries.CollectionChanged += (_, change) =>
        {
            FollowInRows(change);
            Filter.OfferTagsOf(Entries);
            DailyLog.NoticeChangedEntries();
            Papers.NoticeChangedEntries();
            LookBack.NoticeChangedEntries();
            // It looks again by itself each time it is opened.
            if (ShowsSearch)
                Search.NoticeChangedEntries();
            OnPropertyChanged(nameof(EmptyPageText));
            OnPropertyChanged(nameof(MenuPuff));
        };
        DailyLog.PropertyChanged += FollowForTheMenu;
        Papers.PropertyChanged += FollowForTheMenu;

        var isNewHere = Entries.Count == 0 && !DailyLog.HasPosts && !Papers.HasPapers;
        ProgramPlace = programPlace is null
            ? null
            : new ProgramPlaceViewModel(programPlace, appMenu, files, HasUnsavedWords, isNewHere);
        AppMenu = appMenu is null
            ? null
            : new AppMenuViewModel(appMenu, isOfferedElsewhere: ProgramPlace?.IsAsked == true);
        ProgramPlace?.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName is nameof(ProgramPlaceViewModel.IsMoving) or nameof(ProgramPlaceViewModel.IsAsked))
                OnPropertyChanged(nameof(IsBrowsing));
        };

        // Someone who has used the app before has found the way in already.
        if (!guides.WasWelcomed && isNewHere)
            _place = Place.Welcome;
        // Right after the app asked where it goes, or has just gone there.
        WelcomeHeading = ProgramPlace is { IsAsked: true } || notice is not null ? "Let's get started" : "Welcome to Inse";
        Guide = new GuideViewModel(this, guides);
        Help = new HelpViewModel(Guide, guides);
    }

    /// <param name="notice">
    /// Something to say once about the diary just opened, or null.
    /// </param>
    /// <param name="appMenu">Null where the app can't put itself in one.</param>
    /// <param name="programPlace">Null for a copy of the app that has no file to move.</param>
    /// <param name="screenshots">Null where the app can't have one taken.</param>
    /// <param name="zooms">Null to show every text at its usual size at first.</param>
    public static async Task<DiaryViewModel> LoadAsync(
        IDiaryStore store,
        TimeProvider clock,
        IReviewScheduler scheduler,
        LeitnerLadder ladder,
        Random random,
        IDiaryKeeper keeper,
        IFilePicker files,
        IThemeKeeper themes,
        IPaperOpener opener,
        IShownDays shownDays,
        IQuickCapture quickCapture,
        ISessionSize sessionSize,
        IGuideKeeper guides,
        string? notice = null,
        IAppMenu? appMenu = null,
        IProgramPlace? programPlace = null,
        IScreenshots? screenshots = null,
        IZoomKeeper? zooms = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(ladder);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(themes);
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(shownDays);
        ArgumentNullException.ThrowIfNull(quickCapture);
        ArgumentNullException.ThrowIfNull(sessionSize);
        ArgumentNullException.ThrowIfNull(guides);

        var entries = await store.GetAllAsync();
        return new DiaryViewModel(
            store, clock, scheduler, ladder, random, keeper, files, themes, opener, shownDays,
            quickCapture, sessionSize, guides, notice, appMenu, programPlace, screenshots, zooms,
            entries.OrderByDescending(entry => entry.CreatedAt),
            await store.GetDayLogsAsync(),
            await store.GetPapersAsync());
    }

    public IAttachments Attachments => _store.Attachments;

    /// <summary>
    /// How large an entry is where it is read, on its page and in a session: it
    /// is the same text, and the same eyes.
    /// </summary>
    public ZoomViewModel PageZoom { get; }

    /// <summary>Every entry, also the ones the filter hides.</summary>
    public ObservableCollection<Entry> Entries { get; }

    // The entries as rows, for the list

    /// <summary>
    /// One row for each of <see cref="Entries"/> that is shown, in the same
    /// order. A new collection each time the filter changes, so a long list is
    /// drawn once and not row by row.
    /// </summary>
    public ObservableCollection<EntryRow> Rows
    {
        get => _rows;
        private set => SetField(ref _rows, value);
    }

    /// <summary>
    /// The row of <see cref="SelectedEntry"/>, and what the page shows.
    /// </summary>
    public EntryRow? SelectedRow
    {
        get => Rows.FirstOrDefault(row => row.Entry == SelectedEntry);
        set => SelectedEntry = value?.Entry;
    }

    /// <summary>
    /// Brings the headings up to date in an app left open past midnight.
    /// </summary>
    public void NoticeANewDay()
    {
        if (_today == Today())
            return;

        // "This week" may let other entries through than it did yesterday.
        _today = Today();
        ShowWhatMatches();
        LookBack.NoticeANewDay();
        DailyLog.NoticeANewDay();
        _themes.NoticeANewDay();
    }

    /// <summary>What the page says while no entry is on it.</summary>
    public string EmptyPageText =>
        Entries.Count == 0 ? "What you learn goes here, as a question and its answer. Inse asks you again later, so that it stays with you."
        : Rows.Count == 0 ? "No entry matches the filter."
        : "Choose an entry to read it here.";

    private EntryRow RowOf(Entry entry, Entry? above) => new(
        entry,
        above?.CreatedOn == entry.CreatedOn
            ? null
            : TimeText.DayHeading(entry.CreatedOn, _today));

    private Entry? EntryAbove(int row) => row == 0 ? null : Rows[row - 1].Entry;

    // Keeps Rows in step with Entries. An entry that comes or goes can also
    // move the day's heading to or from the one below it.
    private void FollowInRows(NotifyCollectionChangedEventArgs change)
    {
        switch (change.Action)
        {
            case NotifyCollectionChangedAction.Add:
                ShowIfItMatches((Entry)change.NewItems![0]!, change.NewStartingIndex);
                break;

            case NotifyCollectionChangedAction.Remove
                when IndexOfRow((Entry)change.OldItems![0]!) is var gone and >= 0:
                Rows.RemoveAt(gone);
                RenewHeading(gone);
                break;

            case NotifyCollectionChangedAction.Remove:
                break;

            // An entry that no longer matches keeps its row until the filter
            // changes: it must not vanish while it is worked on (DESIGN §4).
            case NotifyCollectionChangedAction.Replace:
                var entry = (Entry)change.NewItems![0]!;
                if (IndexOfRow(entry) is var changed and >= 0)
                    Rows[changed] = RowOf(entry, EntryAbove(changed));
                else
                    ShowIfItMatches(entry, change.NewStartingIndex);
                break;

            default:
                throw new NotSupportedException($"The entries never {change.Action}.");
        }
    }

    private int IndexOfRow(Entry entry)
    {
        for (var i = 0; i < Rows.Count; i++)
        {
            if (Rows[i].Entry == entry)
                return i;
        }

        return -1;
    }

    private void ShowIfItMatches(Entry entry, int indexInEntries)
    {
        if (!Filter.Matches(entry))
            return;

        // Below every row whose entry comes before it.
        var before = Entries.Take(indexInEntries).ToHashSet();
        var index = Rows.TakeWhile(row => before.Contains(row.Entry)).Count();

        Rows.Insert(index, RowOf(entry, EntryAbove(index)));
        RenewHeading(index + 1);
    }

    private void RenewHeading(int index)
    {
        if (index < Rows.Count
            && RowOf(Rows[index].Entry, EntryAbove(index)) is var row
            && row.DayHeading != Rows[index].DayHeading)
            Rows[index] = row;
    }

    // A list on screen may drop its selection along with a replaced row, so
    // it is put back, and announced, since the row it means is a new one.
    private void KeepSelection(Action change)
    {
        var selected = SelectedEntry;
        change();
        SelectedEntry = selected;
        AnnounceThePage();
    }

    // Filtering the list (DESIGN §4)

    public FilterViewModel Filter { get; }

    /// <summary>Back to every entry, with nothing in front of the list.</summary>
    public void ShowWholeDiary()
    {
        Settings = null;
        GoTo(Place.Entries);
        Filter.Clear();
    }

    // Bound to the tags on the page. An object, because Avalonia binds a
    // button to a method with one parameter only when it is that.
    public void ShowTag(object tag) => Filter.ShowAlone((Tag)tag);

    // The entry on the page stays if it is still in the list. Otherwise the
    // first that matches takes its place, so a search shows what it found.
    private void ShowWhatMatches()
    {
        var selected = SelectedEntry;

        var rows = new ObservableCollection<EntryRow>();
        foreach (var entry in Entries.Where(Filter.Matches))
            rows.Add(RowOf(entry, rows.LastOrDefault()?.Entry));
        Rows = rows;

        SelectedEntry = selected is not null && IndexOfRow(selected) >= 0
            ? selected
            : Rows.FirstOrDefault()?.Entry;
        // A tag without entries is kept only while it is asked for.
        Filter.OfferTagsOf(Entries);
        AnnounceThePage();
        OnPropertyChanged(nameof(EmptyPageText));
    }

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    // Selecting an entry, and deleting it

    public Entry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (!SetField(ref _selectedEntry, value))
                return;

            AnnounceThePage();
            OnPropertyChanged(nameof(CanDeleteEntry));
            OnPropertyChanged(nameof(CanEditEntry));
            OnPropertyChanged(nameof(CanTagEntry));
            PutAsideWhatIsOnThePage();
        }
    }

    private void AnnounceThePage()
    {
        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(CanGoBackToLookBack));
        OnPropertyChanged(nameof(SelectedSource));
        OnPropertyChanged(nameof(CanAddSource));
    }

    // The question and the boxes that belong to the entry on the page.
    private void PutAsideWhatIsOnThePage()
    {
        EntryToDelete = null;
        Tagging = null;
        Sourcing = null;
    }

    public bool CanDeleteEntry => SelectedEntry is not null;

    /// <summary>
    /// The entry the delete question is about, or null when none is asked:
    /// the answer deletes exactly this one (ARCHITECTURE).
    /// </summary>
    public Entry? EntryToDelete
    {
        get => _entryToDelete;
        private set
        {
            if (!SetField(ref _entryToDelete, value))
                return;

            OnPropertyChanged(nameof(IsConfirmingDelete));
            OnPropertyChanged(nameof(CanChooseAction));
        }
    }

    public bool IsConfirmingDelete => EntryToDelete is not null;

    /// <summary>
    /// True while the selected entry's buttons show: neither the delete
    /// question nor the box for tags or a source has taken their place.
    /// </summary>
    public bool CanChooseAction => EntryToDelete is null && Tagging is null && Sourcing is null;

    public void AskToDeleteEntry() => EntryToDelete = SelectedEntry;

    public void CancelDelete() => EntryToDelete = null;

    // Bound to the question's Delete button: it only awaits (ARCHITECTURE).
    public async void DeleteEntry() => await DeleteEntryAsync();

    public async Task DeleteEntryAsync()
    {
        var entry = EntryToDelete
            ?? throw new InvalidOperationException("No entry is waiting to be deleted.");

        // Cleared before the save, like adding: a double click finds no
        // question left to answer.
        EntryToDelete = null;
        SelectedEntry = null;

        await _store.DeleteAsync(entry.Id);
        Entries.Remove(entry);
    }

    // Writing: a new entry, or an old one's words again

    /// <summary>
    /// The sheet for a new entry or an edit, or null: it lies over the diary,
    /// which stays in sight behind it (DESIGN §10).
    /// </summary>
    public WritingViewModel? Writing
    {
        get => _writing;
        private set
        {
            if (SetField(ref _writing, value))
                OnPropertyChanged(nameof(IsBrowsing));
        }
    }

    public void StartNewEntry()
    {
        _newEntry.Source.Offer(Papers.All);
        Writing = _newEntry;
    }

    private void ShowNewEntry(Entry entry)
    {
        Entries.Insert(0, entry);
        OpenEntry(entry);
    }

    // What was just written, or asked for by name, must be in sight.
    private void OpenEntry(Entry entry)
    {
        EntryFromLookBack = null;
        _entryFromTheLog = null;
        GoTo(Place.Entries);
        if (!Filter.Matches(entry))
            Filter.Clear();

        SelectedEntry = entry;
    }

    public bool CanEditEntry => SelectedEntry is not null;

    public void StartEdit()
    {
        var entry = SelectedEntry
            ?? throw new InvalidOperationException("No entry is selected to edit.");

        Writing = new EditViewModel(
            entry, _store, _files, _clock, new SourcePickerViewModel(Papers.All, entry.Source), _panels,
            finished: () => FinishEdit(entry));
    }

    private void FinishEdit(Entry entry)
    {
        Writing = null;
        RedrawRow(entry);
    }

    // An Entry announces no changes, so its row is replaced to be drawn again
    // (ARCHITECTURE).
    private void RedrawRow(Entry entry) =>
        KeepSelection(() => Entries[Entries.IndexOf(entry)] = entry);

    // Tagging an entry

    public bool CanTagEntry => SelectedEntry is not null;

    /// <summary>
    /// The tags being changed on the page, or null (ARCHITECTURE).
    /// </summary>
    public TaggingViewModel? Tagging
    {
        get => _tagging;
        private set
        {
            if (SetField(ref _tagging, value))
                OnPropertyChanged(nameof(CanChooseAction));
        }
    }

    public void StartTagging()
    {
        var entry = SelectedEntry
            ?? throw new InvalidOperationException("No entry is selected to tag.");

        Sourcing = null; // one box at a time: Enter saves the open one
        Tagging = new TaggingViewModel(entry, _store, finished: () => FinishTagging(entry));
    }

    private void FinishTagging(Entry entry)
    {
        Tagging = null;
        RedrawRow(entry);
    }

    // Where the entry on the page came from (DESIGN §9)

    /// <summary>Its source, or null.</summary>
    public SourceNote? SelectedSource =>
        SelectedEntry is { } entry ? Papers.NoteOf(entry) : null;

    /// <summary>
    /// False in a diary without papers, where nothing asks for a source. One
    /// that is set is changed where the words are.
    /// </summary>
    public bool CanAddSource =>
        SelectedEntry is { Source: null } && Papers.HasPapers && Sourcing is null;

    /// <summary>The source being given on the page, or null.</summary>
    public SourcingViewModel? Sourcing
    {
        get => _sourcing;
        private set
        {
            if (!SetField(ref _sourcing, value))
                return;

            OnPropertyChanged(nameof(CanAddSource));
            OnPropertyChanged(nameof(CanChooseAction));
        }
    }

    public void StartSourcing()
    {
        var entry = SelectedEntry
            ?? throw new InvalidOperationException("No entry is selected to give a source.");

        Tagging = null;
        Sourcing = new SourcingViewModel(
            entry, new SourcePickerViewModel(Papers.All, entry.Source), _store,
            finished: () => FinishSourcing(entry));
    }

    private void FinishSourcing(Entry entry)
    {
        Sourcing = null;
        RedrawRow(entry);
    }

    // Bound to the source under the title: it only awaits (ARCHITECTURE).
    public async void OpenSource() => await OpenSourceAsync();

    /// <summary>
    /// Opens the paper the entry came from at its page, or goes to what the
    /// diary knows about it when there is no PDF to open.
    /// </summary>
    public async Task OpenSourceAsync()
    {
        if (SelectedSource is not { Paper: { } paper } source)
            return;

        if (!source.HasPdf)
        {
            OpenPaper(paper);
        }
        else if (await Papers.OpenPdfAsync(paper, SelectedEntry!.Source!.Page) is { } problem)
        {
            OpenPapers();
            Papers.ShowProblem(paper, problem);
        }
    }

    // What stands beside the navigation: the entries, the daily log, the
    // papers, the search, an old day, "Your data" or Help. In a new diary also
    // the welcome, and where the quick start ends

    private enum Place
    {
        Entries,
        DailyLog,
        Papers,
        Search,
        LookBack,
        YourData,
        Help,
        Welcome,
        EndOfQuickStart,
    }

    public DailyLogViewModel DailyLog { get; }

    public PapersViewModel Papers { get; }

    public SearchViewModel Search { get; }

    public LookBackViewModel LookBack { get; }

    public bool ShowsEntries => _place == Place.Entries;

    public bool ShowsDailyLog => _place == Place.DailyLog;

    public bool ShowsPapers => _place == Place.Papers;

    public bool ShowsSearch => _place == Place.Search;

    public bool ShowsLookBack => _place == Place.LookBack;

    public bool ShowsYourData => _place == Place.YourData;

    public bool ShowsHelp => _place == Place.Help;

    public bool ShowsWelcome => _place == Place.Welcome;

    /// <summary>Nobody is welcomed twice.</summary>
    public string WelcomeHeading { get; }

    public bool ShowsEndOfQuickStart => _place == Place.EndOfQuickStart;

    /// <summary>
    /// Whether "Diary" is where the menu says we are: the welcome stands where
    /// the entries will be.
    /// </summary>
    public bool IsAtTheDiary => ShowsEntries || ShowsWelcome || ShowsEndOfQuickStart;

    /// <summary>
    /// Shows today. From an entry opened in the log it goes back to where that
    /// was, a day or the book.
    /// </summary>
    public void OpenDailyLog()
    {
        var comesBack = ShowsEntries && _entryFromTheLog is { } entry && entry == SelectedEntry;
        LeaveTheEntriesFor(Place.DailyLog);
        if (!comesBack)
            DailyLog.Open();
    }

    private void OpenFromTheLog(Entry entry)
    {
        OpenEntry(entry);
        _entryFromTheLog = entry;
    }

    public void OpenPapers() => LeaveTheEntriesFor(Place.Papers);

    public void OpenSearch()
    {
        LeaveTheEntriesFor(Place.Search);
        Search.Open();
    }

    /// <summary>
    /// Shows an old day, another each time someone comes to the page. From an
    /// entry opened there it goes back to the day being read, like the button
    /// on the entry, and it does nothing on the page itself.
    /// </summary>
    public void OpenLookBack()
    {
        if (CanGoBackToLookBack)
        {
            GoBackToLookBack();
            return;
        }

        var comesFromElsewhere = !ShowsLookBack;
        LeaveTheEntriesFor(Place.LookBack);
        if (comesFromElsewhere)
            LookBack.Open();
    }

    /// <summary>True on an entry that was opened from "Look back".</summary>
    public bool CanGoBackToLookBack =>
        ShowsEntries && EntryFromLookBack is { } entry && entry == SelectedEntry;

    public void GoBackToLookBack()
    {
        LeaveTheEntriesFor(Place.LookBack);
        LookBack.Return();
    }

    private Entry? EntryFromLookBack
    {
        get => _entryFromLookBack;
        set
        {
            if (SetField(ref _entryFromLookBack, value))
                OnPropertyChanged(nameof(CanGoBackToLookBack));
        }
    }

    private void OpenFromLookBack(Entry entry)
    {
        OpenEntry(entry);
        EntryFromLookBack = entry;
    }

    private void LeaveTheEntriesFor(Place place)
    {
        EntryFromLookBack = null;
        _entryFromTheLog = null;
        PutAsideWhatIsOnThePage();
        Settings = null;
        GoTo(place);
    }

    /// <summary>False while the log is open as a book, which takes the whole window.</summary>
    public bool ShowsMenu => !(ShowsDailyLog && DailyLog.IsReading);

    /// <summary>
    /// What Puff does beside the app's name, or null where the page has it: in
    /// large on an empty one, and walking on "Look back" (DESIGN §10).
    /// </summary>
    public PuffPose? MenuPuff => _place switch
    {
        Place.Entries => Entries.Count > 0 ? PuffPose.Perched : null,
        Place.DailyLog => DailyLog.HasPuff ? null : PuffPose.Reading,
        Place.Papers => Papers.HasPapers ? PuffPose.Reading : null,
        Place.Search => PuffPose.Searching,
        // Whatever the backups do: it never looks worried (DESIGN §5).
        Place.YourData => PuffPose.Asleep,
        Place.Help => PuffPose.Reading,
        Place.LookBack or Place.Welcome or Place.EndOfQuickStart => null,
        _ => throw new UnreachableException($"Unknown place: {_place}"),
    };

    // What the places say of themselves.
    private void FollowForTheMenu(object? place, PropertyChangedEventArgs change)
    {
        if (change.PropertyName is nameof(DailyLogViewModel.HasPuff) or nameof(PapersViewModel.HasPapers))
            OnPropertyChanged(nameof(MenuPuff));
        if (change.PropertyName is nameof(DailyLogViewModel.IsReading))
            OnPropertyChanged(nameof(ShowsMenu));
    }

    private void GoTo(Place place)
    {
        var isFromTheWelcome = ShowsWelcome;
        if (!SetField(ref _place, place))
            return;

        // Every way on from there is an answer, the menu's too.
        if (isFromTheWelcome)
            _ = _guides.RememberWelcomeAsync();

        OnPropertyChanged(nameof(ShowsEntries));
        OnPropertyChanged(nameof(ShowsDailyLog));
        OnPropertyChanged(nameof(ShowsMenu));
        OnPropertyChanged(nameof(ShowsPapers));
        OnPropertyChanged(nameof(ShowsSearch));
        OnPropertyChanged(nameof(ShowsLookBack));
        OnPropertyChanged(nameof(ShowsYourData));
        OnPropertyChanged(nameof(ShowsHelp));
        OnPropertyChanged(nameof(ShowsWelcome));
        OnPropertyChanged(nameof(ShowsEndOfQuickStart));
        OnPropertyChanged(nameof(IsAtTheDiary));
        OnPropertyChanged(nameof(MenuPuff));

        // Begun afresh the next time. One still at work, such as on a long
        // backup, is kept, to say how it went to whoever comes back.
        if (!ShowsYourData && YourData is { CanAct: true })
            YourData = null;
    }

    // What a search found (DESIGN §4)

    private void OpenDay(DateOnly day)
    {
        OpenDailyLog();
        DailyLog.Show(day);
    }

    private void OpenPaper(Paper paper)
    {
        OpenPapers();
        Papers.Show(paper);
    }

    private async Task ReadWhatWasFoundAsync(Paper paper, int page, string words)
    {
        if (await Papers.OpenPdfAsync(paper, page) is { } problem)
        {
            OpenPapers();
            Papers.ShowProblem(paper, problem);
            return;
        }

        Reader?.LookFor(words);
    }

    // Papers (DESIGN §9)

    /// <summary>
    /// The sheet for adding or changing a paper, or null: over the diary, like
    /// <see cref="Writing"/>.
    /// </summary>
    public PaperSheetViewModel? PaperSheet
    {
        get => _paperSheet;
        private set
        {
            if (SetField(ref _paperSheet, value))
                OnPropertyChanged(nameof(IsBrowsing));
        }
    }

    private void WriteFrom(Paper paper, bool isAnswer)
    {
        if (!_fromPapers.TryGetValue((paper.Id, isAnswer), out var sheet) || !sheet.HasWords)
        {
            sheet = new NewEntryViewModel(
                _store, _files, _clock,
                new SourcePickerViewModel(Papers.All, Source.From(paper.Id, page: null, isAnswer)), _panels,
                added: entry => ShowNewEntryFrom(paper, entry),
                closed: () => Writing = null,
                title: isAnswer ? PapersViewModel.QuestionAbout(paper) : "");
            _fromPapers[(paper.Id, isAnswer)] = sheet;
        }

        sheet.Source.Offer(Papers.All);
        Writing = sheet;
    }

    // The paper's page lists it, so there is no need to leave.
    private void ShowNewEntryFrom(Paper paper, Entry entry)
    {
        if (entry.Source?.PaperId == paper.Id)
            Entries.Insert(0, entry);
        else
            ShowNewEntry(entry);
    }

    private void ShowEntriesFrom(Paper paper) => Filter.ShowPaperAlone(paper);

    private void NoticeChangedPapers()
    {
        // The filter lets go of a paper that is deleted, which is no reason to
        // leave the papers.
        var place = _place;
        Filter.OfferPapers(Papers.All);
        GoTo(place);
        AnnounceThePage();
        Search.NoticeChangedPapers();
    }

    // Reading a paper (DESIGN §9)

    /// <summary>
    /// The paper being read, or null. It takes the whole window, and what was
    /// there is as it was once it closes: the diary, or a session.
    /// </summary>
    public ReaderViewModel? Reader
    {
        get => _reader;
        private set
        {
            if (!SetField(ref _reader, value))
                return;

            OnPropertyChanged(nameof(IsBrowsing));
            OnPropertyChanged(nameof(ShowsDiary));
            OnPropertyChanged(nameof(ShowsSession));
        }
    }

    private async Task ReadAsync(Paper paper, string file, int? page)
    {
        if (!_besidePapers.TryGetValue(paper.Id, out var writing))
        {
            writing = new PassageEntryViewModel(
                _store, _files, _clock, paper, _panels, added: ShowNewEntryFromAPage);
            _besidePapers[paper.Id] = writing;
        }

        PutAsideWhatIsOnThePage();
        Settings = null;
        var reader = new ReaderViewModel(
            paper, file, page, _opener, Entries, writing,
            new ReaderActions(
                BackText: Session is not null ? "Back" : ShowsPapers ? "Papers" : ShowsSearch ? "Search" : "Diary",
                Closed: CloseReader,
                OpenElsewhereAsync: Papers.OpenElsewhereAsync,
                OpenEntry: LeaveTheReaderFor,
                CanOpenEntries: Session is null));
        Reader = reader;
        await reader.OpenAsync();
    }

    private void CloseReader()
    {
        Reader = null;
        Papers.NoticeChangedPlace();
    }

    private void LeaveTheReaderFor(Entry entry)
    {
        Reader?.Close();
        OpenEntry(entry);
    }

    private void ShowNewEntryFromAPage(Entry entry)
    {
        Entries.Insert(0, entry);
        Reader?.NoticeSaved(entry.HasQuestion
            ? $"Saved. It comes back {TimeText.Return(_ladder.IntervalForBox(entry.ReviewState.Box))}."
            : "Saved. Without a question it isn't asked in review.");
    }

    // Reviewing

    /// <summary>
    /// The session in progress, or null while browsing: the diary's own
    /// alternatives, held as one property (ARCHITECTURE).
    /// </summary>
    public SessionViewModel? Session
    {
        get => _session;
        private set
        {
            if (!SetField(ref _session, value))
                return;

            // The page behind it may show an entry that was just failed.
            if (value is null)
                LookBack.NoticeAnswers();

            OnPropertyChanged(nameof(IsBrowsing));
            OnPropertyChanged(nameof(ShowsDiary));
            OnPropertyChanged(nameof(ShowsSession));
        }
    }

    /// <summary>
    /// True while the diary itself is in use: not in a session, writing, about
    /// to practise, being replaced by a copy, and not while the app asks where
    /// it goes or closes to move there.
    /// </summary>
    public bool IsBrowsing =>
        ShowsDiary && !_isOutOfUse && Writing is null && PaperSheet is null && PracticeStart is null
        && ProgramPlace is not ({ IsMoving: true } or { IsAsked: true });

    /// <summary>
    /// True while the diary is on screen, in use or behind a sheet.
    /// </summary>
    public bool ShowsDiary => Session is null && Reader is null;

    /// <summary>
    /// True while a session is on screen, and not behind a paper opened from it.
    /// </summary>
    public bool ShowsSession => Session is not null && Reader is null;

    /// <summary>
    /// Reviews from everything, whatever the list shows: a filter is asked for
    /// each time and never remembered (DESIGN §4).
    /// </summary>
    public void StartReview() => StartReview(Entries, filter: null);

    /// <summary>Reviews only what the list shows, this once.</summary>
    public void StartFilteredReview() => StartReview(EntriesShown(), Filter.Description);

    private void StartReview(IReadOnlyCollection<Entry> entries, string? filter)
    {
        PutAsideForASession();
        Session = new ReviewViewModel(
            entries, filter, _store, _scheduler, _ladder, _clock, _random, _sessionSize.Entries,
            logOf: DailyLog.PostsOf,
            sources: Papers,
            tagged: RedrawRow,
            practise: AskHowToPractise,
            finished: () => Session = null)
        {
            Zoom = PageZoom,
        };
    }

    // Free practice

    // The one just written, while the quick start shows what practice is.
    private Entry? EntryOfTheQuickStart =>
        Guide.IsQuickStart ? Entries.FirstOrDefault(entry => entry.HasQuestion) : null;

    /// <summary>
    /// The question before free practice, over the diary, or null.
    /// </summary>
    public PracticeStartViewModel? PracticeStart
    {
        get => _practiceStart;
        private set
        {
            if (SetField(ref _practiceStart, value))
                OnPropertyChanged(nameof(IsBrowsing));
        }
    }

    public void AskHowToPractise()
    {
        PutAsideForASession();
        if (EntryOfTheQuickStart is { } justWritten)
        {
            Practise(new PracticePlan([justWritten], PracticeOrder.NewestFirst, Filter: null));
            return;
        }

        PracticeStart = new PracticeStartViewModel(
            Entries, EntriesShown(), Filter.Description,
            start: plan =>
            {
                Practise(plan);
                PracticeStart = null;
            },
            cancel: () => PracticeStart = null);
        Session = null;
    }

    // Handed no scheduler: practice must not be able to move a box (DESIGN §4).
    private void Practise(PracticePlan plan) =>
        Session = new PracticeViewModel(
            plan.Entries, plan.Order, plan.Filter, _store, _clock, _random, _sessionSize.Entries,
            logOf: DailyLog.PostsOf,
            sources: Papers,
            tagged: RedrawRow,
            finished: () => Session = null)
        {
            Zoom = PageZoom,
        };

    // As they are now: a session goes through the same entries to its end,
    // also when tagging one takes it out of the filter.
    private List<Entry> EntriesShown() => [.. Rows.Select(row => row.Entry)];

    // A session can change the same entry's tags, which would leave a box
    // still open under the list showing the old ones.
    private void PutAsideForASession()
    {
        Settings = null;
        PutAsideWhatIsOnThePage();
    }

    // Keeping the diary safe

    public AutomaticBackupViewModel AutomaticBackup { get; }

    /// <summary>
    /// Something to say once about the diary just opened, or null.
    /// </summary>
    public string? Notice
    {
        get => _notice;
        private set => SetField(ref _notice, value);
    }

    public void DismissNotice() => Notice = null;

    /// <summary>The "Your data" page, or null until it is opened.</summary>
    public YourDataViewModel? YourData
    {
        get => _yourData;
        private set => SetField(ref _yourData, value);
    }

    /// <summary>
    /// Shows whether the diary is backed up, and the way to the rest. From a
    /// part of the page it goes back to that overview.
    /// </summary>
    public void OpenYourData()
    {
        if (ShowsYourData)
        {
            Settings = null;
            YourData!.ShowOverview();
            return;
        }

        YourData ??= new YourDataViewModel(
            _keeper, _files, _clock, AutomaticBackup,
            shown: () => Filter.Description is { } filter
                ? new ShownEntries(filter, EntriesShown().Select(entry => entry.Id).ToHashSet())
                : null,
            hasLog: () => DailyLog.HasPosts,
            broughtBack: Show);
        LeaveTheEntriesFor(Place.YourData);
    }

    /// <summary>
    /// Called before a copy replaces this diary. What was written into it from
    /// then on would be lost, so nothing on it can be used any more.
    /// </summary>
    internal void PutOutOfUse()
    {
        _isOutOfUse = true;
        OnPropertyChanged(nameof(IsBrowsing));
    }

    // Puts an entry that came back where it would have been all along, and
    // the paper it came from.
    private void Show(LostEntryOffer lost)
    {
        if (lost.Paper is { } paper)
            Papers.Take(paper);

        Show([lost.Entry]);
    }

    /// <summary>
    /// Puts entries that came from elsewhere where they belong in time. What
    /// is on the page stays there.
    /// </summary>
    internal void Show(IReadOnlyList<Entry> entries)
    {
        foreach (var entry in entries)
        {
            var index = 0;
            while (index < Entries.Count && Entries[index].CreatedAt > entry.CreatedAt)
                index++;

            KeepSelection(() => Entries.Insert(index, entry));
        }
    }

    // Settings: the theme and the like

    /// <summary>The settings, or null while closed.</summary>
    public SettingsViewModel? Settings
    {
        get => _settings;
        private set => SetField(ref _settings, value);
    }

    // The button that opens them closes them too.
    public void ToggleSettings() => Settings = Settings is null
        ? new SettingsViewModel(_themes, _clock, _sessionSize, AppMenu, ProgramPlace, finished: CloseSettings)
        : null;

    public void OpenSettings()
    {
        if (Settings is null)
            ToggleSettings();
    }

    public void CloseSettings() => Settings = null;

    /// <summary>Inse in the computer's app menu, or null where it can't be.</summary>
    public AppMenuViewModel? AppMenu { get; }

    /// <summary>The folder Inse's file is in, or null for a copy that has none to move.</summary>
    public ProgramPlaceViewModel? ProgramPlace { get; }

    // Everything that is kept only until the app closes, or is on screen now.
    private bool HasUnsavedWords() =>
        Writing is not null || PaperSheet is not null
        || _newEntry.HasWords || DailyLog.HasUnsavedWords
        || _fromPapers.Values.Any(sheet => sheet.HasWords)
        || _besidePapers.Values.Any(sheet => !Entry.IsBlank(sheet.Title, sheet.Body));

    // The guides, and Help

    /// <summary>The guide's box, which lies over everything else.</summary>
    public GuideViewModel Guide { get; }

    public HelpViewModel Help { get; }

    public void OpenHelp()
    {
        Help.OpenOverview();
        LeaveTheEntriesFor(Place.Help);
    }

    public void OpenFullGuide()
    {
        Help.OpenFullGuide();
        LeaveTheEntriesFor(Place.Help);
    }

    public void OpenShortcuts()
    {
        Help.OpenShortcuts();
        LeaveTheEntriesFor(Place.Help);
    }

    internal void ShowTheEndOfQuickStart() => LeaveTheEntriesFor(Place.EndOfQuickStart);

    // Quick capture (DESIGN §9)

    /// <summary>
    /// The keys that open quick capture from any program, for the menu to show
    /// under its name, or null.
    /// </summary>
    public string? CaptureKeys
    {
        get => _captureKeys;
        private set => SetField(ref _captureKeys, value);
    }

    public void OpenQuickCapture() => _quickCapture.Open();

    /// <summary>Looks up the keys, which can be changed outside the diary.</summary>
    public async Task LoadCaptureKeysAsync() =>
        CaptureKeys = (await _quickCapture.FindKeysAsync())?.ToString();
}
