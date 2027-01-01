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
using Avalonia.Threading;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The page a session runs on, and its keys: which key means what is decided
/// here, and whether it may be done now by the view model (ARCHITECTURE).
/// </summary>
public partial class SessionView : UserControl
{
    private TopLevel? _window;
    private SessionViewModel? _session;
    private readonly PuffDancer _dancer;

    // Whether Puff stays still, for someone who asked for less motion.
    private bool _isStill;

    public SessionView()
    {
        InitializeComponent();
        ArrowReading.AddTo(Page);
        _dancer = new PuffDancer(EndPuff, Confetti);
        AskAboutMotion();
        ZoomKeys.HearWheel(Page, () => _session?.Zoom);
        LiftButton.Click += (_, _) =>
        {
            LiftNext();
            FocusOnce.Shown(NextAction);
        };
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void AskAboutMotion() => _isStill = await SystemMotion.IsReducedAsync();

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
        Follow(DataContext as SessionViewModel);
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        // Not while a paper opened from here is in front of it.
        if (e.Handled || _session is null || !IsEffectivelyVisible)
            return;

        e.Handled = e.KeyModifiers == KeyModifiers.None
            ? Do(e, _session)
            : !_session.IsSessionOver && ZoomKeys.Do(e, KeyModifiers.Control, _session.Zoom);
    }

    // By the key's place as well as its letter: on a French keyboard the key
    // marked 1 types "&".
    private bool Do(KeyEventArgs pressed, SessionViewModel session)
    {
        switch (pressed)
        {
            case { Key: Key.Space } when session.CanReveal:
                session.Reveal();
                return true;

            case { Key: Key.C } when session.HasCoveredParts:
                LiftNext();
                return true;

            case { Key: Key.D1 or Key.NumPad1 } or { PhysicalKey: PhysicalKey.Digit1 }
                when session.CanAnswer:
                session.Pass();
                return true;

            case { Key: Key.D2 or Key.NumPad2 } or { PhysicalKey: PhysicalKey.Digit2 }
                when session.CanAnswer:
                session.Fail();
                return true;

            case { Key: Key.T } when session.CanAnswer:
                session.StartTagging();
                return true;

            case { Key: Key.U } when session.CanUndo:
                session.Undo();
                return true;

            case { Key: Key.L } when session.CanToggleLog:
                session.ToggleLog();
                return true;

            case { Key: Key.Space } when session.CanKeepGoing:
                session.KeepGoing();
                return true;

            case { Key: Key.Escape } when session.CanFinish:
                session.Finish();
                return true;

            // An arrow means a choice, which a second press of Space doesn't.
            case { Key: Key.Left or Key.Right } when session.CanAnswer && !Bar.IsKeyboardFocusWithin:
                return PassButton.Focus(NavigationMethod.Directional);

            case { Key: Key.Left or Key.Right or Key.Up or Key.Down }
                when session is { IsSessionOver: true, CanKeepGoing: false } && !Ending.IsKeyboardFocusWithin:
                return BackButton.Focus(NavigationMethod.Directional);

            default:
                return false;
        }
    }

    // Which covers are up is nothing the session knows or keeps: only Reveal
    // counts, and a cover is a paper laid over the figure.
    private void LiftNext() => _ = Question.LiftNext() || Figures.LiftNext();

    // The focus goes where the next action is

    private void Follow(SessionViewModel? session)
    {
        if (_session is not null)
            _session.PropertyChanged -= OnSessionChanged;

        _session = session;
        _dancer.Stop();
        if (session is null)
            return;

        session.PropertyChanged += OnSessionChanged;
        FocusOnce.Shown(NextAction);
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_session is not null && e.PropertyName is nameof(SessionViewModel.IsRevealed)
            or nameof(SessionViewModel.CurrentEntry) or nameof(SessionViewModel.CanKeepGoing)
            or nameof(SessionViewModel.IsTagging))
            FocusOnce.Shown(NextAction);

        if (e.PropertyName is nameof(SessionViewModel.Dance))
            Dance();
        else if (_session is { IsSessionOver: false })
            _dancer.Stop();

        // Under a long answer the log opens out of sight. Once it has been
        // laid out, the page scrolls to it.
        if (_session is { IsLogOpen: true } && e.PropertyName is nameof(SessionViewModel.IsLogOpen))
            Dispatcher.UIThread.Post(ScrollToTheLog, DispatcherPriority.Input);
    }

    // Once the end is on screen: Puff is where the layout puts it.
    private void Dance() => Dispatcher.UIThread.Post(
        () =>
        {
            if (!_isStill && _session is { } session && IsOn(ThemeKeeper.DancesResource))
                _dancer.Begin(session.Dance, withConfetti: IsOn(ThemeKeeper.ConfettiResource));
        },
        DispatcherPriority.Input);

    private bool IsOn(string resource) => this.FindResource(resource) is true;

    // With the space the bar covers below it, and from its top when it is
    // taller than the page.
    private void ScrollToTheLog()
    {
        const double UnderTheBar = 100;
        var height = Math.Min(DayLog.Bounds.Height + UnderTheBar, Page.Viewport.Height);
        DayLog.BringIntoView(new Rect(0, 0, DayLog.Bounds.Width, height));
    }

    // Two presses of Space must not go wrong. Once an answer shows the focus
    // is on the page itself, not on Pass; and when the last answer can still be
    // undone it is on nothing, not on the way out.
    private Control? NextAction() => _session switch
    {
        null or { IsTagging: true } => null,
        { CanReveal: true } => RevealButton,
        { IsSessionOver: false } => Page,
        { CanKeepGoing: true } => KeepGoingButton,
        { CanUndo: true } => null,
        _ => BackButton,
    };
}
