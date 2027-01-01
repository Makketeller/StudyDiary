// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How large one text is shown, in steps (DESIGN §10). It changes how the text
/// looks on this screen, and nothing in the diary.
/// </summary>
public sealed class ZoomViewModel : ViewModelBase, IZoom
{
    /// <summary>In percent. Closer together where the eye sees a small step.</summary>
    internal static readonly ImmutableArray<int> Steps =
        [50, 60, 70, 80, 90, 100, 110, 125, 150, 175, 200, 250, 300];

    private const int Usual = 100;

    private readonly string _key;
    private readonly IZoomKeeper? _keeper;
    private int _percent;

    /// <param name="key">What it is remembered by.</param>
    /// <param name="keeper">Null to begin at 100% each time.</param>
    internal ZoomViewModel(string key, IZoomKeeper? keeper)
    {
        _key = key;
        _keeper = keeper;
        // The file can hold anything (DESIGN §7).
        _percent = Math.Clamp(keeper?.PercentOf(key) ?? Usual, Steps[0], Steps[^1]);
    }

    public int Percent
    {
        get => _percent;
        private set
        {
            if (!SetField(ref _percent, value))
                return;

            OnPropertyChanged(nameof(Scale));
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(CanBeLarger));
            OnPropertyChanged(nameof(CanBeSmaller));
            // It never throws, and nothing waits for it.
            _ = _keeper?.RememberAsync(_key, value);
        }
    }

    /// <summary>1 for the usual size.</summary>
    public double Scale => Percent / 100.0;

    public string Text => $"{Percent}%";

    public bool CanBeLarger => Percent < Steps[^1];

    public bool CanBeSmaller => Percent > Steps[0];

    public void Larger() => Percent = Steps.FirstOrDefault(step => step > Percent, Steps[^1]);

    public void Smaller() => Percent = Steps.LastOrDefault(step => step < Percent, Steps[0]);

    public void Reset() => Percent = Usual;
}
