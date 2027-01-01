// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The guide's box, beside whatever is open: the quick start, a chapter of the
/// full guide, a line of Help, or a tip. One at a time. It watches the diary and
/// says what fits there. The two guides also hold back what they did not ask for
/// (DESIGN §10).
/// </summary>
public sealed class GuideViewModel : ViewModelBase
{
    private readonly DiaryViewModel _diary;
    private readonly IGuideKeeper _keeper;

    private Guide? _guide;
    private int _step;
    private Func<GuideLine?>? _look;
    private GuideLine? _line;

    private IReadOnlyList<INotifyPropertyChanged> _followed = [];
    private bool _isLooking;
    private bool _hasMoreToSee;

    internal GuideViewModel(DiaryViewModel diary, IGuideKeeper keeper)
    {
        _diary = diary;
        _keeper = keeper;

        diary.Entries.CollectionChanged += (_, _) => Look();
        FollowWhatIsOpen();
    }

    // What the box shows

    public bool IsShown => Line is not null;

    /// <summary>What it says now, or null while no guide is open.</summary>
    public GuideLine? Line
    {
        get => _line;
        private set
        {
            var wasShown = IsShown;
            if (!SetField(ref _line, value))
                return;

            OnPropertyChanged(nameof(Heading));
            OnPropertyChanged(nameof(StopText));
            OnPropertyChanged(nameof(Holds));
            OnPropertyChanged(nameof(HasPuff));
            if (wasShown != IsShown)
                OnPropertyChanged(nameof(IsShown));
        }
    }

    /// <summary>
    /// Which guide it is. Only the quick start counts its steps, to show how
    /// short it is: a count anywhere else would show what is left (DESIGN §5).
    /// </summary>
    public string? Heading => _guide switch
    {
        null => null,
        { Kind: GuideKind.QuickStart } quick => $"{quick.Name}, step {_step + 1} of {quick.Steps.Length}",
        _ => _guide.Name,
    };

    /// <summary>The button that closes the guide, or null where the other one is enough.</summary>
    public string? StopText => (_guide?.Kind, Line?.Button) switch
    {
        (GuideKind.QuickStart, null) => "Skip",
        (GuideKind.Chapter, _) when !IsLastStep => "Stop here",
        _ => null,
    };

    /// <summary>
    /// True while only what the guide asks for can be used, so that nobody ends
    /// up somewhere it does not speak of. A tip and a line of Help ask nothing.
    /// </summary>
    public bool Holds => _guide?.Kind is GuideKind.QuickStart or GuideKind.Chapter && Line is { IsFree: false };

    /// <summary>
    /// Puff stands on the box, except where the page itself has it: on "Look
    /// back", where it walks, and at the end of a session (DESIGN §10).
    /// </summary>
    public bool HasPuff => IsShown
        && _diary is not { Session.IsSessionOver: true } and not { Session: null, ShowsLookBack: true, LookBack.HasDay: true };

    internal bool IsQuickStart => _guide?.Kind == GuideKind.QuickStart;

    private bool IsLastStep => _guide is { } guide && _step == guide.Steps.Length - 1;

    // Beginning and leaving

    public void StartQuickStart() => Look(() => Begin(QuickStart.Make(), step: 0));

    /// <summary>Begins a chapter, at the step where it was left.</summary>
    internal void Start(GuideChapter chapter)
    {
        // A later version may have fewer steps than the one it was left in.
        var left = _keeper.StepIn(chapter.Key);
        Look(() => Begin(chapter.AsGuide(), left < chapter.Steps.Length ? left : 0));
    }

    /// <summary>Goes where a topic of Help is done, and keeps its words in sight there.</summary>
    internal void GoTo(HelpTopic topic) => Look(() =>
    {
        End();
        topic.Go!(_diary);
        // The shortcuts are all there is to say about them.
        if (topic != HelpTopic.KeyboardShortcuts)
            Begin(BesideWhatIsOpen(topic, GuideKind.Topic, topic.Title), step: 0);
    });

    public void Next() => Look(Advance);

    /// <summary>Closes the guide. A chapter is picked up again from Help.</summary>
    public void Stop() => Look(End);

    private void Begin(Guide guide, int step)
    {
        // They would lie in the way, with nothing to close them by.
        if (guide.Kind is GuideKind.QuickStart or GuideKind.Chapter)
            _diary.CloseSettings();

        _guide = guide;
        _step = step;
        _look = guide.Steps[step].Begin(_diary);
    }

    private void Advance()
    {
        // The button may be pressed twice before it is gone.
        if (_guide is not { } guide)
            return;

        if (!IsLastStep)
        {
            Begin(guide, _step + 1);
            // The last step only says that this was it, so whoever reads it is done.
            if (guide is { Kind: GuideKind.Chapter, Key: { } chapter })
                _ = IsLastStep ? _keeper.RememberFinishedAsync(chapter) : _keeper.RememberStepAsync(chapter, _step);
            return;
        }

        End();
        if (guide.Kind == GuideKind.QuickStart)
            _diary.ShowTheEndOfQuickStart();
        else if (guide.Kind == GuideKind.Chapter)
            _diary.OpenFullGuide();
    }

    private void End()
    {
        _guide = null;
        _look = null;
    }

    // Watching the diary

    private void Look() => Look(change: null);

    // What a step does, and what it sees, makes the diary change again. Those
    // changes are looked at once this look is over, not in the middle of it.
    private void Look(Action? change)
    {
        if (_isLooking)
        {
            _hasMoreToSee = true;
            return;
        }

        _isLooking = true;
        try
        {
            change?.Invoke();
            do
            {
                _hasMoreToSee = false;
                FollowWhatIsOpen();
                TakeNoteOfWhatOpened();
                SayWhatFits();
            }
            while (_hasMoreToSee);
        }
        finally
        {
            _isLooking = false;
        }
    }

    private void SayWhatFits()
    {
        while (_look is { } look)
        {
            if (look() is { } line)
            {
                Line = line;
                // The same words can belong to the next step, or be said in a session.
                OnPropertyChanged(nameof(Heading));
                OnPropertyChanged(nameof(HasPuff));
                OnPropertyChanged(nameof(Holds));
                return;
            }

            Advance();
        }

        Line = null;
    }

    private void FollowWhatIsOpen()
    {
        INotifyPropertyChanged?[] open =
        [
            _diary, _diary.Filter, _diary.DailyLog, _diary.DailyLog.Writing, _diary.Papers, _diary.LookBack,
            _diary.Writing, _diary.Writing?.Symbols, _diary.Writing?.Constants,
            _diary.Session, _diary.YourData, _diary.Reader?.Writing,
        ];
        var following = open.OfType<INotifyPropertyChanged>().ToList();

        foreach (var gone in _followed.Except(following))
            gone.PropertyChanged -= OnSomethingChanged;
        foreach (var added in following.Except(_followed))
            added.PropertyChanged += OnSomethingChanged;
        _followed = following;
    }

    private void OnSomethingChanged(object? sender, PropertyChangedEventArgs e) => Look();

    // Tips

    private void TakeNoteOfWhatOpened()
    {
        var opened = Tip.All.Where(tip => !_keeper.HasSeenTip(tip.Key) && tip.IsOpen(_diary)).ToList();

        // What is opened beside a guide is explained by it.
        if (_guide is not null and not { Kind: GuideKind.Tip })
        {
            foreach (var tip in opened)
                _ = _keeper.RememberTipAsync(tip.Key);
            return;
        }

        // One at a time. With tips turned off none counts as seen, for whoever
        // turns them on.
        if (opened.Count == 0 || !_keeper.ShowsTips || _look?.Invoke() is not null)
            return;

        _ = _keeper.RememberTipAsync(opened[0].Key);
        Begin(BesideWhatIsOpen(opened[0].Topic, GuideKind.Tip, "Tip"), step: 0);
    }

    // It belongs to what is open, and goes with it.
    private static Guide BesideWhatIsOpen(HelpTopic topic, GuideKind kind, string name) => new(kind, name,
    [
        new GuideStep(diary =>
        {
            var place = PlaceIn(diary);
            return () => PlaceIn(diary).Equals(place) ? new GuideLine(topic.How, topic.Target, "OK") : null;
        }),
    ]);

    private static object PlaceIn(DiaryViewModel diary) =>
        (diary.ShowsEntries, (diary.ShowsDailyLog, diary.DailyLog.ShowsDay, diary.DailyLog.Writing), diary.ShowsPapers, diary.ShowsSearch, diary.ShowsLookBack,
            diary.ShowsYourData && diary.YourData is { ShowsOverview: true },
            (diary.Writing, diary.Writing?.IsCoveredBySheet, diary.Writing?.Symbols.IsOpen,
                diary.Writing?.Constants.IsOpen),
            (diary.PaperSheet, diary.PracticeStart, (diary.Session, diary.Session?.IsSessionOver), diary.Settings),
            (diary.Reader, diary.Reader?.Writing.HasPassage, diary.Reader?.Writing.Use));
}
