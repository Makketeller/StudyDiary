// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Lets Puff dance, frame by frame. How it moves is <see cref="PuffDance"/>'s,
/// and before it Puff stands in its pose.
/// </summary>
internal sealed class PuffDancer(Puff puff, Confetti confetti)
{
    private readonly Random _random = new();

    private PuffDance? _dance;
    private TimeSpan _ends;
    private TimeSpan? _begun;
    private bool _awaitsFrame;

    public void Begin(DanceKind kind, bool withConfetti)
    {
        Stop();
        if (kind == DanceKind.None || !puff.IsEffectivelyVisible)
            return;

        _dance = new PuffDance(kind);
        _ends = _dance.Duration;
        if (withConfetti && _dance.ConfettiAt.Count > 0)
        {
            var falling = _dance.HasConfettiFalling ? ConfettiPiece.Fall(_random, _dance.Duration) : [];
            confetti.Pieces = [.. ConfettiPiece.Throw(_random, _dance.ConfettiAt), .. falling];
            var gone = confetti.Pieces.Max(piece => piece.Begins) + ConfettiPiece.Lasts;
            _ends = gone > _ends ? gone : _ends;
        }

        AwaitFrame();
    }

    public void Stop()
    {
        _dance = null;
        _begun = null;
        puff.Dance = null;
        confetti.Pieces = [];
        confetti.InvalidateVisual();
    }

    private void AwaitFrame()
    {
        if (_awaitsFrame || TopLevel.GetTopLevel(puff) is not { } window)
            return;

        _awaitsFrame = true;
        window.RequestAnimationFrame(OnFrame);
    }

    // The time is that of the screen, and only counts from the first one on.
    private void OnFrame(TimeSpan time)
    {
        _awaitsFrame = false;
        if (_dance is not { } dance)
            return;

        _begun ??= time;
        var since = time - _begun.Value;
        // It stays on its feet afterwards.
        puff.Dance = dance.At(since);
        // From Puff's middle, wherever the words have put it.
        confetti.From = puff.TranslatePoint(new Point(puff.Bounds.Width / 2, puff.Bounds.Height / 2), confetti) ?? default;
        confetti.Since = since;
        if (since < _ends)
            AwaitFrame();
    }
}
