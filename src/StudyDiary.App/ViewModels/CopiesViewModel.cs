// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using System.Collections.ObjectModel;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The copies of a diary to choose from, and restoring one (DESIGN §7). Used
/// on the "Your data" screen and on the damaged one.
/// </summary>
public sealed class CopiesViewModel : ViewModelBase
{
    private readonly ICopyKeeper _keeper;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;
    private readonly string _diaryName;

    private CopyRow? _selected;
    private CopyRow? _copyToRestore;
    private string? _problem;
    private bool _isBusy;

    public CopiesViewModel(
        ICopyKeeper keeper, IFilePicker files, TimeProvider clock, string diaryName)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(diaryName);

        _keeper = keeper;
        _files = files;
        _clock = clock;
        _diaryName = diaryName;
    }

    /// <summary>A copy, and the line the list shows for it.</summary>
    /// <param name="When">For the middle of a sentence.</param>
    public sealed record CopyRow(DiaryCopy Copy, string Name, string When, string Kind);

    /// <summary>Newest first, with a file the user chose on top.</summary>
    public ObservableCollection<CopyRow> Rows { get; } = [];

    public CopyRow? Selected
    {
        get => _selected;
        set
        {
            if (!SetField(ref _selected, value))
                return;

            CopyToRestore = null;
            Problem = null;
            OnPropertyChanged(nameof(CanUseSelected));
        }
    }

    public bool CanUseSelected => Selected is not null && !_isBusy;

    public bool CanChooseFile => !_isBusy;

    /// <summary>Why the last thing tried did not work, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    public async Task LoadAsync()
    {
        var copies = await _keeper.FindCopiesAsync();
        Selected = null;
        Rows.Clear();
        foreach (var copy in copies)
            Rows.Add(RowFor(copy.Copy, copy.Kind));
    }

    // Bound to the button for a backup kept anywhere else: it only awaits.
    public async void ChooseFile() => await ChooseFileAsync();

    public async Task ChooseFileAsync()
    {
        if (await _files.ChooseBackupAsync() is not { } file)
            return;

        var row = RowFor(BackupFile.At(file), Path.GetFileName(file));
        Rows.Insert(0, row);
        Selected = row;
    }

    // Restoring

    /// <summary>
    /// The copy the question is about, or null when none is asked: the
    /// answer restores exactly this one (ARCHITECTURE).
    /// </summary>
    public CopyRow? CopyToRestore
    {
        get => _copyToRestore;
        private set
        {
            if (SetField(ref _copyToRestore, value))
                OnPropertyChanged(nameof(Question));
        }
    }

    public string? Question => CopyToRestore is null
        ? null
        : $"Replace everything in \"{_diaryName}\" with the copy from {CopyToRestore.When}? "
          + "What is there now is kept first, and will be in this list.";

    public async void AskToRestore() => await AskToRestoreAsync();

    // Checked before the question is asked, so a copy that cannot be opened
    // is never offered as an answer.
    public async Task AskToRestoreAsync()
    {
        var row = Selected ?? throw new InvalidOperationException("No copy is selected.");

        await WhileBusyAsync(async () =>
        {
            Problem = ProblemWith(await _keeper.CheckAsync(row.Copy));
            if (Problem is null)
                CopyToRestore = row;
        });
    }

    public void CancelRestore() => CopyToRestore = null;

    public async void Restore() => await RestoreAsync();

    public async Task RestoreAsync()
    {
        var row = CopyToRestore
            ?? throw new InvalidOperationException("No copy is waiting to be restored.");

        // Cleared first, like every answer: a double click finds no question.
        CopyToRestore = null;
        await WhileBusyAsync(() => _keeper.RestoreAsync(row.Copy));
    }

    /// <summary>Why a copy cannot be opened, in words, or null if it can.</summary>
    internal static string? ProblemWith(CopyCheck check) => check switch
    {
        CopyCheck.Passed => null,
        CopyCheck.Newer => "That copy was saved by a newer version of StudyDiary. "
            + "Update StudyDiary to open it.",
        CopyCheck.Refused refused =>
            $"That copy can't be opened, so nothing has been changed. {refused.Detail.Message}",
        _ => throw new ArgumentOutOfRangeException(nameof(check), check, "Unknown check."),
    };

    private CopyRow RowFor(DiaryCopy copy, string kind) =>
        new(copy, TimeText.WhenAlone(copy.TakenAt, _clock), TimeText.When(copy.TakenAt, _clock), kind);

    private async Task WhileBusyAsync(Func<Task> action)
    {
        SetBusy(true);
        try
        {
            await action();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"That didn't work, and nothing has been changed. {e.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        OnPropertyChanged(nameof(CanUseSelected));
        OnPropertyChanged(nameof(CanChooseFile));
    }
}
