// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The Help page: both guides, and what the app can do as a list to search. The
/// chapters of the full guide and the keyboard shortcuts are pages of their own
/// in it.
/// </summary>
public sealed class HelpViewModel : ViewModelBase
{
    private readonly GuideViewModel _guide;
    private readonly IGuideKeeper _keeper;

    private Part _part;
    private string _words = "";
    private IReadOnlyList<HelpTopicRow> _topics;

    internal HelpViewModel(GuideViewModel guide, IGuideKeeper keeper)
    {
        _guide = guide;
        _keeper = keeper;
        _topics = Find();
    }

    /// <summary>
    /// Raised each time a part is asked for, for the view to take the keyboard there.
    /// </summary>
    public event Action? Opened;

    private enum Part
    {
        Overview,
        FullGuide,
        Shortcuts,
    }

    public bool ShowsOverview => _part == Part.Overview;

    public bool ShowsFullGuide => _part == Part.FullGuide;

    public bool ShowsShortcuts => _part == Part.Shortcuts;

    public void OpenOverview() => Open(Part.Overview);

    public void OpenFullGuide() => Open(Part.FullGuide);

    public void OpenShortcuts() => Open(Part.Shortcuts);

    private void Open(Part part)
    {
        _part = part;
        OnPropertyChanged(nameof(ShowsOverview));
        OnPropertyChanged(nameof(ShowsFullGuide));
        OnPropertyChanged(nameof(ShowsShortcuts));
        // A chapter may have been finished since.
        OnPropertyChanged(nameof(Chapters));
        Opened?.Invoke();
    }

    // The two guides

    public void StartQuickStart() => _guide.StartQuickStart();

    /// <summary>The chapters of the full guide, the finished ones with a check mark.</summary>
    public IReadOnlyList<GuideChapterRow> Chapters =>
    [
        .. GuideChapter.All.Select(chapter => new GuideChapterRow(
            chapter.Name, chapter.About, _keeper.HasFinished(chapter.Key), () => _guide.Start(chapter))),
    ];

    // What the app can do

    public string Words
    {
        get => _words;
        set
        {
            // A text box says null while it is being taken down.
            if (SetField(ref _words, value ?? ""))
                Topics = Find();
        }
    }

    public IReadOnlyList<HelpTopicRow> Topics
    {
        get => _topics;
        private set
        {
            if (SetField(ref _topics, value))
                OnPropertyChanged(nameof(FindsNothing));
        }
    }

    public bool FindsNothing => Topics.Count == 0;

    private IReadOnlyList<HelpTopicRow> Find() =>
    [
        .. HelpTopic.All.Where(topic => topic.Matches(Words)).Select(topic => new HelpTopicRow(
            topic.Title, topic.How, topic.Go is null ? null : () => _guide.GoTo(topic))),
    ];

    // Tips

    public bool ShowsTips
    {
        get => _keeper.ShowsTips;
        // Bound to the check box: like a bound method it only starts the work
        // (ARCHITECTURE).
        set => SetShowsTips(value);
    }

    private async void SetShowsTips(bool shows) => await SetShowsTipsAsync(shows);

    public async Task SetShowsTipsAsync(bool shows)
    {
        await _keeper.ShowTipsAsync(shows);
        OnPropertyChanged(nameof(ShowsTips));
    }

    public IReadOnlyList<ShortcutGroup> Shortcuts => ShortcutGroup.All;
}

/// <summary>A chapter on the Help page.</summary>
public sealed class GuideChapterRow(string name, string about, bool isFinished, Action start)
{
    public string Name { get; } = name;

    public string About { get; } = about;

    public bool IsFinished { get; } = isFinished;

    /// <summary>What a screen reader says, which can't see the check mark.</summary>
    public string Label => IsFinished ? $"{Name}, finished" : Name;

    public void Start() => start();
}

/// <summary>A thing the app can do, on the Help page.</summary>
/// <param name="go">Goes there, or null where there is no one place.</param>
public sealed class HelpTopicRow(string title, string how, Action? go)
{
    public string Title { get; } = title;

    public string How { get; } = how;

    public bool HasPlace => go is not null;

    /// <summary>What a screen reader says of the button, which looks the same on every row.</summary>
    public string Label => $"Go there: {Title}";

    public void Go() => go?.Invoke();
}
