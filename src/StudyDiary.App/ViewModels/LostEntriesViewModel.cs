// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.ObjectModel;
using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The entries that are gone from the diary and still in a copy of it (DESIGN
/// §7). It looks through every copy of this diary by itself, and through a
/// single one when asked.
/// </summary>
public sealed class LostEntriesViewModel : ViewModelBase
{
    private readonly IDiaryKeeper _keeper;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly Action<LostEntryOffer> _broughtBack;

    private CopyChoice? _selected;
    private string? _message;
    private string? _problem;

    // Goes up with each look, so that one still under way when another copy is
    // chosen adds nothing to the new list.
    private int _look;

    /// <param name="broughtBack">Told of each entry the diary holds again.</param>
    public LostEntriesViewModel(
        IDiaryKeeper keeper, IFilePicker files, TimeProvider clock, Action<LostEntryOffer> broughtBack)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(broughtBack);

        _keeper = keeper;
        _files = files;
        _clock = clock;
        _broughtBack = broughtBack;
    }

    /// <summary>Where to look: some copies, and what they are called.</summary>
    public sealed record CopyChoice(string Name, IReadOnlyList<DiaryCopy> Copies);

    /// <summary>All the copies first, and then each by itself.</summary>
    public ObservableCollection<CopyChoice> Choices { get; } = [];

    public CopyChoice? Selected
    {
        get => _selected;
        set
        {
            // A list on screen sets null while it is taken down.
            if (value is not null && SetField(ref _selected, value))
                Look();
        }
    }

    /// <summary>The last deleted first, as far as the copies can tell.</summary>
    public ObservableCollection<LostEntryRow> Rows { get; } = [];

    /// <summary>What the look is doing or has found, or null for a list.</summary>
    public string? Message
    {
        get => _message;
        private set => SetField(ref _message, value);
    }

    /// <summary>Which copies could not be looked in, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    /// <summary>Finds the copies and looks through all of them.</summary>
    public async Task LoadAsync()
    {
        Message = "Looking through your copies…";
        var copies = await _keeper.FindCopiesAsync();

        Choices.Add(new CopyChoice(
            "All copies of this diary",
            [.. copies.Where(copy => copy.IsOfThisDiary).Select(copy => copy.Copy)]));
        foreach (var copy in copies)
            Choices.Add(new CopyChoice($"{TimeText.WhenAlone(copy.Copy.TakenAt, _clock)}, {Lower(copy.Kind)}", [copy.Copy]));

        _selected = Choices[0];
        OnPropertyChanged(nameof(Selected));
        await LookAsync();
    }

    // Bound to the button for a backup kept anywhere else: it only awaits.
    public async void ChooseFile() => await ChooseFileAsync();

    public async Task ChooseFileAsync()
    {
        if (await _files.ChooseBackupAsync() is not { } file)
            return;

        var choice = new CopyChoice(Path.GetFileName(file), [BackupFile.At(file)]);
        Choices.Insert(Math.Min(1, Choices.Count), choice);
        Selected = choice;
    }

    // Starts from a choice in the list, which has nothing to await it with.
    private async void Look() => await LookAsync();

    // Newest first, so an entry comes back as it was last. What is found
    // shows at once: reading every copy can take a moment.
    private async Task LookAsync()
    {
        var look = ++_look;
        var choice = Selected!;
        Rows.Clear();
        Problem = null;
        Message = choice.Copies.Count == 0
            ? "There is no copy of your diary to look in yet."
            : choice.Copies.Count == 1 ? "Looking through the copy…" : "Looking through your copies…";

        var found = new HashSet<Guid>();
        var problems = new List<string>();
        foreach (var copy in choice.Copies)
        {
            var (lost, problem) = await FindIn(copy);
            if (look != _look)
                return;

            if (problem is not null)
                problems.Add(problem);
            foreach (var offer in lost.Where(offer => found.Add(offer.Entry.Id)))
                Rows.Add(new LostEntryRow(offer, WhenOf(copy), _broughtBack));
        }

        Problem = problems.Count switch
        {
            0 => null,
            1 when choice.Copies.Count == 1 => problems[0],
            1 => "One copy couldn't be read, so it was left out.",
            var several => $"{several} copies couldn't be read, so they were left out.",
        };

        if (choice.Copies.Count > 0)
            Message = Rows.Count > 0 || problems.Count == choice.Copies.Count
                ? null
                : choice.Copies.Count == 1
                    ? $"Every entry in the copy from {WhenOf(choice.Copies[0])} is still in your diary."
                    : "Every entry in your copies is still in your diary.";
    }

    private async Task<(IReadOnlyList<LostEntryOffer> Lost, string? Problem)> FindIn(DiaryCopy copy)
    {
        try
        {
            return CopiesViewModel.ProblemWith(await _keeper.CheckAsync(copy)) is { } problem
                ? ([], problem)
                : (await _keeper.FindLostEntriesAsync(copy), null);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return ([], $"The copy couldn't be read. {e.Message}");
        }
    }

    private string WhenOf(DiaryCopy copy) => TimeText.When(copy.TakenAt, _clock);

    // Such as "automatic backup" after a comma, but "StudyDiary's own copy".
    private static string Lower(string kind) =>
        kind.StartsWith("StudyDiary", StringComparison.Ordinal)
            ? kind
            : char.ToLowerInvariant(kind[0]) + kind[1..];
}
