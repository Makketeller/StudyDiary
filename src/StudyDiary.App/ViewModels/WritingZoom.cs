// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How large the three texts of the writing sheet are: each by itself, or all
/// of them together. Together each goes a step from where it is, so what was
/// made larger than the rest stays larger.
/// </summary>
public sealed class WritingZoom : ViewModelBase, IZoom
{
    private readonly ZoomViewModel[] _all;

    internal WritingZoom(IZoomKeeper? keeper = null)
    {
        Question = new ZoomViewModel("question", keeper);
        Answer = new ZoomViewModel("answer", keeper);
        Preview = new ZoomViewModel("preview", keeper);
        _all = [Question, Answer, Preview];
        foreach (var zoom in _all)
            zoom.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(Text) or nameof(CanBeLarger) or nameof(CanBeSmaller))
                    OnPropertyChanged(e.PropertyName);
            };
    }

    public ZoomViewModel Question { get; }

    public ZoomViewModel Answer { get; }

    public ZoomViewModel Preview { get; }

    /// <summary>What they have in common, or that they differ.</summary>
    public string Text => _all.All(zoom => zoom.Percent == Question.Percent) ? Question.Text : "Mixed";

    public bool CanBeLarger => _all.Any(zoom => zoom.CanBeLarger);

    public bool CanBeSmaller => _all.Any(zoom => zoom.CanBeSmaller);

    public void Larger() => Array.ForEach(_all, zoom => zoom.Larger());

    public void Smaller() => Array.ForEach(_all, zoom => zoom.Smaller());

    public void Reset() => Array.ForEach(_all, zoom => zoom.Reset());
}
