// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Globalization;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// "Look back" (DESIGN §5): memory lane, with an old day and everything written
/// on it, the days around it as stones, and a few entries that are still known.
/// It reports what happened and grades nothing. Beside the entries, like the
/// daily log.
/// </summary>
public sealed class LookBackViewModel : ViewModelBase
{
    private const int FewEntries = 3;

    // More to each side than the widest screen shows.
    private const int StonesToEachSide = 8;

    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly LeitnerLadder _ladder;
    private readonly Random _random;
    private readonly IShownDays _shownDays;
    private readonly IReadOnlyCollection<Entry> _entries;
    private readonly DailyLogViewModel _log;
    private readonly Action<Entry> _openEntry;
    private readonly Dictionary<DateOnly, DateOnly> _shown;

    private DateOnly _today;
    private DateOnly? _day;
    private DayInWords _words = DayInWords.Of([]);
    private int _reviews;
    private Entry? _remembered;

    /// <param name="entries">The diary's own collection, as it changes.</param>
    /// <param name="openEntry">Shows an entry in the diary.</param>
    internal LookBackViewModel(
        IEntryStore store,
        TimeProvider clock,
        LeitnerLadder ladder,
        Random random,
        IShownDays shownDays,
        IReadOnlyCollection<Entry> entries,
        DailyLogViewModel log,
        Action<Entry> openEntry)
    {
        _store = store;
        _clock = clock;
        _ladder = ladder;
        _random = random;
        _shownDays = shownDays;
        _entries = entries;
        _log = log;
        _openEntry = openEntry;
        _shown = new Dictionary<DateOnly, DateOnly>(shownDays.All);
        _today = Today();
    }

    /// <summary>Where the images in the entries and the posts are.</summary>
    public IAttachments Attachments => _store.Attachments;

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    // Coming to the page

    // Called when the page is shown, so it only awaits (ARCHITECTURE).
    internal async void Open() => await OpenAsync();

    /// <summary>Opens on a day that was not shown lately.</summary>
    internal async Task OpenAsync()
    {
        _today = Today();
        var day = Days().ToOpenOn(_random);
        StillWithYou = PickStillKnown(except: day);
        _remembered = null;
        var remembering = ShowAsync(day, isWay: false);

        await CountReviewsAsync();
        await remembering;
    }

    // Called when the page is shown, so it only awaits (ARCHITECTURE).
    internal async void Return() => await ReturnAsync();

    /// <summary>
    /// Shows the page as it was left, for someone who went to look at an entry
    /// on it. Only a day with nothing left on it gives way to another.
    /// </summary>
    private Task ReturnAsync()
    {
        if (!StillHasItsDay())
            return OpenAsync();

        _today = Today();
        NoticeTheTime();
        return NoticeAnswersAsync();
    }

    // What was written on it may have been deleted meanwhile.
    private bool StillHasItsDay() =>
        _day is { } day && (_log.PostsOf(day).Count > 0 || EntriesOf(day).Any());

    private async Task CountReviewsAsync()
    {
        _reviews = await _store.CountReviewsAsync();
        OnPropertyChanged(nameof(SinceText));
    }

    /// <summary>The sky at this moment.</summary>
    public SkyMoment Sky => SkyMoment.At(TimeOnly.FromDateTime(_clock.GetLocalNow().DateTime));

    /// <summary>Lets the sun or the moon move on while the page is open.</summary>
    internal void NoticeTheTime() => OnPropertyChanged(nameof(Sky));

    /// <summary>Keeps "today" true in an app left open past midnight.</summary>
    internal void NoticeANewDay()
    {
        _today = Today();
        AnnounceTheDay();
    }

    // Called when a session closes, so it only awaits (ARCHITECTURE).
    internal async void NoticeAnswers() => await NoticeAnswersAsync();

    private Task NoticeAnswersAsync()
    {
        NoticeChangedEntries();
        return CountReviewsAsync();
    }

    /// <summary>
    /// Brings the page up to date once an entry has come, changed or gone. One
    /// that is no longer known leaves without a word. Someone may be reading,
    /// so what is unfolded stays so, and what did not change is not announced:
    /// drawing an image again loses the place on the page.
    /// </summary>
    internal void NoticeChangedEntries()
    {
        StillWithYou = UnfoldingEntryRow.Updated(StillWithYou, [.. StillWithYou.Select(row => row.Entry)
            .Where(entry => _entries.Contains(entry) && StillKnown.IsTrueOf(entry.ReviewState, _ladder))
            .Select(StillKnownRow)]);
        EntriesOfTheDay = UnfoldingEntryRow.Updated(EntriesOfTheDay, RowsOfTheDay());
        if ((Card == LookBackCard.StillWithYou && !HasStillWithYou) || (Card == LookBackCard.LearnedThatDay && !HasEntries))
            BackToTheDay();
        AnnounceTheDay();
    }

    // The card

    private LookBackCard _card;

    /// <summary>What the card shows. The day, until someone asks for something else.</summary>
    public LookBackCard Card
    {
        get => _card;
        private set
        {
            if (SetField(ref _card, value))
                AnnounceTheCard();
        }
    }

    public bool ShowsLog => Card == LookBackCard.Day && HasPosts;

    /// <summary>Whether the day's entries are listed. They are all there is on a day without a log.</summary>
    public bool ListsEntries => HasEntries && (Card == LookBackCard.LearnedThatDay || (Card == LookBackCard.Day && !HasPosts));

    public bool CanSeeLearned => ShowsLog && HasEntries;

    public bool ShowsStillWithYou => Card == LookBackCard.StillWithYou;

    /// <summary>Whether the card shows something other than what it opens on.</summary>
    public bool CanGoBackToTheDay => Card != LookBackCard.Day;

    // Bound to the buttons.
    public void SeeLearned() => Card = LookBackCard.LearnedThatDay;

    public void SeeStillWithYou() => Card = LookBackCard.StillWithYou;

    public void BackToTheDay() => Card = LookBackCard.Day;

    private void AnnounceTheCard()
    {
        OnPropertyChanged(nameof(ShowsLog));
        OnPropertyChanged(nameof(ListsEntries));
        OnPropertyChanged(nameof(CanSeeLearned));
        OnPropertyChanged(nameof(ShowsStillWithYou));
        OnPropertyChanged(nameof(CanGoBackToTheDay));
    }

    // The day

    private OldDays Days()
    {
        var written = _entries.Select(entry => entry.CreatedOn)
            .Concat(_log.All.Select(post => post.CreatedOn))
            .GroupBy(day => day)
            .ToDictionary(day => day.Key, day => day.Count());
        return new OldDays(written, _shown, _today);
    }

    public bool HasDay => _day is not null;

    /// <summary>Such as "A year ago this week", or null for no day.</summary>
    public string? Heading => _day is { } day ? TimeText.Ago(day, _today) : null;

    /// <summary>
    /// Such as "Monday 22 December 2025", or null for no day. Announced only
    /// when a day is shown, which the view goes to the top of the page for.
    /// </summary>
    public string? Date => _day is { } day ? TimeText.Day(day) : null;

    /// <summary>
    /// The day's log. It cannot change while the page is open, since a post is
    /// only changed on the log's own page.
    /// </summary>
    public ImmutableArray<LogPostText> Posts => _words.Posts;

    public bool HasPosts => !Posts.IsEmpty;

    /// <summary>The log's picture where it stands beside the words, or null (<see cref="DayInWords"/>).</summary>
    public string? Picture => _words.Picture;

    /// <summary>Whether the log is a single line, which stands in large letters.</summary>
    public bool IsOneLine => _words.IsOneLine;

    private ImmutableArray<UnfoldingEntryRow> _entriesOfTheDay = [];

    /// <summary>What was written in the diary that day, in the order it was.</summary>
    public ImmutableArray<UnfoldingEntryRow> EntriesOfTheDay
    {
        get => _entriesOfTheDay;
        private set
        {
            if (value == _entriesOfTheDay)
                return;

            _entriesOfTheDay = value;
            OnPropertyChanged(nameof(EntriesOfTheDay));
            OnPropertyChanged(nameof(HasEntries));
            OnPropertyChanged(nameof(LearnedText));
            AnnounceTheCard();
        }
    }

    public bool HasEntries => !EntriesOfTheDay.IsEmpty;

    /// <summary>Such as "3 things you learned that day".</summary>
    public string LearnedText => EntriesOfTheDay.Length == 1
        ? "One thing you learned that day"
        : $"{EntriesOfTheDay.Length} things you learned that day";

    // The lane

    private ImmutableArray<LaneStone> _stones = [];

    /// <summary>The days written on around this one, from first to last.</summary>
    public ImmutableArray<LaneStone> Stones
    {
        get => _stones;
        private set
        {
            if (value.SequenceEqual(_stones))
                return;

            _stones = value;
            OnPropertyChanged(nameof(Stones));
        }
    }

    /// <summary>
    /// Whether the shown day was gone to from another one on the page, so that
    /// Puff goes there too. It stands on the first day already.
    /// </summary>
    public bool WasGoneTo { get; private set; }

    /// <summary>Shows the day of a stone. The one Puff stands on leads back to its day.</summary>
    public async void GoTo(DateOnly day) => await GoToAsync(day);

    internal Task GoToAsync(DateOnly day)
    {
        if (day != _day)
            return ShowAsync(day);

        BackToTheDay();
        return Task.CompletedTask;
    }

    private DayStep? _earlier;
    private DayStep? _later;

    /// <summary>The written day before this one, or null.</summary>
    public DayStep? Earlier
    {
        get => _earlier;
        private set => SetField(ref _earlier, value);
    }

    /// <summary>The written day after this one, or null.</summary>
    public DayStep? Later
    {
        get => _later;
        private set => SetField(ref _later, value);
    }

    /// <summary>False when there is no other day to show.</summary>
    public bool CanShowAnother => Days().HasOtherThan(_day);

    // Bound to the buttons: each only awaits (ARCHITECTURE).
    public async void ShowEarlier() => await ShowAsync(Earlier?.Day ?? _day);

    public async void ShowLater() => await ShowAsync(Later?.Day ?? _day);

    public async void ShowAnother() => await ShowAnotherAsync();

    internal Task ShowAnotherAsync() => ShowAsync(Days().AnyBut(_day, _random) ?? _day);

    private async Task ShowAsync(DateOnly? day, bool isWay = true)
    {
        _day = day;
        WasGoneTo = isWay;
        _words = DayInWords.Of(day is { } written ? _log.PostsOf(written) : []);
        EntriesOfTheDay = RowsOfTheDay();
        BackToTheDay();
        AnnounceTheDay();
        NoticeTheTime();
        OnPropertyChanged(nameof(Posts));
        OnPropertyChanged(nameof(HasPosts));
        OnPropertyChanged(nameof(Picture));
        OnPropertyChanged(nameof(IsOneLine));
        AnnounceTheCard();
        OnPropertyChanged(nameof(Date));
        if (day is not { } shown)
            return;

        _shown[shown] = _today;
        foreach (var (old, shownOn) in _shown.ToList())
        {
            if (OldDays.IsForgotten(shownOn, _today))
                _shown.Remove(old);
        }

        await _shownDays.RememberAsync(_shown);
    }

    private DayStep? StepTo(DateOnly? day, DateOnly from) => day is not { } other
        ? null
        : new DayStep(other, TimeText.Step(from, other), FirstLineOf(other));

    private ImmutableArray<LaneStone> StonesAround(DateOnly here, OldDays days)
    {
        var around = days.Around(here, StonesToEachSide);
        var placeHere = around.FirstOrDefault(stone => stone.Day == here).Place;
        return
        [
            .. around.Select(stone => new LaneStone(
                stone.Day,
                stone.Place,
                TimeText.DayBeside(stone.Day, here),
                stone.Day == here ? "" : $"{TimeText.Step(here, stone.Day)}: {string.Concat(FirstLineOf(stone.Day).Select(piece => piece.Text))}",
                stone.Place - placeHere)),
        ];
    }

    private ImmutableArray<TextPiece> FirstLineOf(DateOnly day) =>
        _log.PostsOf(day) is [var first, ..]
            ? MarkdownReader.FirstLine(first.Body)
            : new EntryRow(EntriesOf(day).First(), dayHeading: null).Headline;

    private IEnumerable<Entry> EntriesOf(DateOnly day) =>
        _entries.Where(entry => entry.CreatedOn == day).OrderBy(entry => entry.CreatedAt);

    private ImmutableArray<UnfoldingEntryRow> RowsOfTheDay() => _day is not { } day
        ? []
        : [.. EntriesOf(day).Select(entry => UnfoldingEntryRow.OnItsDay(
            entry, openInDiary: () => _openEntry(entry)))];

    private void AnnounceTheDay()
    {
        var days = Days();
        Earlier = _day is { } from ? StepTo(days.Before(from), from) : null;
        Later = _day is { } start ? StepTo(days.After(start), start) : null;
        Stones = _day is { } here ? StonesAround(here, days) : [];

        OnPropertyChanged(nameof(HasDay));
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(CanShowAnother));
        OnPropertyChanged(nameof(SinceText));
    }

    // Still with you

    private ImmutableArray<UnfoldingEntryRow> _stillWithYou = [];

    /// <summary>
    /// A few of the entries that are still known (<see cref="StillKnown"/>),
    /// others each time. Never how many there are: that number can go down
    /// (DESIGN §5).
    /// </summary>
    public ImmutableArray<UnfoldingEntryRow> StillWithYou
    {
        get => _stillWithYou;
        private set
        {
            if (value == _stillWithYou)
                return;

            _stillWithYou = value;
            OnPropertyChanged(nameof(StillWithYou));
            OnPropertyChanged(nameof(HasStillWithYou));
            AnnounceTheRemembered();
        }
    }

    public bool HasStillWithYou => !StillWithYou.IsEmpty;

    /// <summary>The one of them on the card, or null when there is none.</summary>
    public UnfoldingEntryRow? Remembered =>
        StillWithYou.FirstOrDefault(row => row.Entry == _remembered) ?? StillWithYou.FirstOrDefault();

    public bool HasOthersRemembered => StillWithYou.Length > 1;

    /// <summary>What "still with you" says of it: the answers it goes by, and no more.</summary>
    public string RememberedText => Remembered is { } row
        ? $"You wrote this in {TimeText.Month(row.Entry.CreatedOn)}, and knew it the last time it came back."
        : "";

    // Bound to a button.
    public void RememberAnother()
    {
        if (Remembered is not { } current)
            return;

        _remembered = StillWithYou[(StillWithYou.IndexOf(current) + 1) % StillWithYou.Length].Entry;
        AnnounceTheRemembered();
    }

    private void AnnounceTheRemembered()
    {
        OnPropertyChanged(nameof(Remembered));
        OnPropertyChanged(nameof(HasOthersRemembered));
        OnPropertyChanged(nameof(RememberedText));
    }

    // Not those of the day itself, which are on the page already.
    private ImmutableArray<UnfoldingEntryRow> PickStillKnown(DateOnly? except)
    {
        var known = _entries
            .Where(entry => entry.CreatedOn != except && StillKnown.IsTrueOf(entry.ReviewState, _ladder))
            .ToArray();
        _random.Shuffle(known);

        return [.. known.Take(FewEntries).OrderBy(entry => entry.CreatedAt).Select(StillKnownRow)];
    }

    private UnfoldingEntryRow StillKnownRow(Entry entry) => new(
        entry, TimeText.ShortDay(entry.CreatedOn), openInDiary: () => _openEntry(entry));

    // The whole diary

    /// <summary>
    /// Such as "Kept since 3 October 2025: 412 entries and 1,906 reviews."
    /// These only grow, unless someone deletes something. Not how many days had
    /// something on them: beside the first day, that tells how many had not
    /// (DESIGN §5).
    /// </summary>
    public string SinceText
    {
        get
        {
            var days = _entries.Select(entry => entry.CreatedOn)
                .Concat(_log.All.Select(post => post.CreatedOn)).ToList();
            if (days.Count == 0)
                return "";

            string?[] counts =
            [
                _entries.Count == 0 ? null : Count(_entries.Count, "entry", "entries"),
                _reviews == 0 ? null : Count(_reviews, "review", "reviews"),
            ];
            var said = string.Join(" and ", counts.OfType<string>());
            return $"Kept since {TimeText.ShortDay(days.Min())}{(said == "" ? "" : $": {said}")}.";
        }
    }

    private static string Count(int number, string one, string many) =>
        $"{number.ToString("N0", CultureInfo.InvariantCulture)} {(number == 1 ? one : many)}";
}
