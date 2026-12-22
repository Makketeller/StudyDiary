// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The review screen, and its keys: which key means what is decided here,
/// and whether it may be done now by the view model (ARCHITECTURE).
/// </summary>
public partial class ReviewView : UserControl
{
    private TopLevel? _window;
    private ReviewViewModel? _review;

    public ReviewView()
    {
        InitializeComponent();
    }

    // The keys are listened for on the window, so they work wherever the last
    // click put the focus.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this);
        if (_window is not null)
            _window.KeyDown += OnWindowKeyDown;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
            _window.KeyDown -= OnWindowKeyDown;
        Follow(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as ReviewViewModel);
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || _review is null || e.KeyModifiers != KeyModifiers.None)
            return;

        e.Handled = Do(e, _review);
    }

    // By the key's place as well as its letter: on a French keyboard the key
    // marked 1 types "&".
    private static bool Do(KeyEventArgs pressed, ReviewViewModel review)
    {
        switch (pressed)
        {
            case { Key: Key.Space } when review.CanReveal:
                review.Reveal();
                return true;

            case { Key: Key.D1 or Key.NumPad1 } or { PhysicalKey: PhysicalKey.Digit1 }
                when review.CanAnswer:
                review.Pass();
                return true;

            case { Key: Key.D2 or Key.NumPad2 } or { PhysicalKey: PhysicalKey.Digit2 }
                when review.CanAnswer:
                review.Fail();
                return true;

            case { Key: Key.U } when review.CanUndo:
                review.Undo();
                return true;

            case { Key: Key.Space } when review.CanKeepGoing:
                review.KeepGoing();
                return true;

            case { Key: Key.Escape } when review.CanFinish:
                review.Finish();
                return true;

            default:
                return false;
        }
    }

    // The focus goes where the next action is

    private void Follow(ReviewViewModel? review)
    {
        if (_review is not null)
            _review.PropertyChanged -= OnReviewChanged;

        _review = review;
        if (review is null)
            return;

        review.PropertyChanged += OnReviewChanged;
        FocusOnce.Shown(NextAction);
    }

    private void OnReviewChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_review is not null && e.PropertyName is nameof(ReviewViewModel.IsRevealed)
            or nameof(ReviewViewModel.CurrentEntry) or nameof(ReviewViewModel.CanKeepGoing)
            or nameof(ReviewViewModel.IsTagging))
            FocusOnce.Shown(NextAction);
    }

    // Two presses of Space must not go wrong. Once an answer shows the focus
    // is on the page itself, not on Pass; and when the last answer can still be
    // undone it is on nothing, not on the way out of review.
    private Control? NextAction() => _review switch
    {
        null or { IsTagging: true } => null,
        { CanReveal: true } => RevealButton,
        { IsSessionOver: false } => Page,
        { CanKeepGoing: true } => KeepGoingButton,
        { CanUndo: true } => null,
        _ => BackButton,
    };
}
