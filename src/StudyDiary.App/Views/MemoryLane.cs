// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Memory lane: the hills, a stone to press for each day, and Puff on the one
/// that is shown (DESIGN §5). The way it goes from one to another is
/// <see cref="PuffWalk"/>'s; this moves everything along.
/// </summary>
public sealed class MemoryLane : Panel
{
    private const double PuffWidth = 84;
    private const double StoneWidth = 58;
    private const double StoneHeight = 24;

    // Room for the longest date, and less than there is between two stones.
    private const double ButtonWidth = 140;

    // However far away a day is, Puff is there after this many stones.
    private const int LongestWayInStones = 7;

    private readonly LanePicture _picture = new();
    private readonly Canvas _stones = new();
    private readonly Puff _puff = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private readonly List<StoneInSight> _inSight = [];

    private ImmutableArray<LaneStone> _days = [];
    private LaneStone? _here;
    private double _to;
    private WalkMoment _now;
    private PuffWalk? _walk;
    private TimeSpan? _begun;
    private bool _awaitsFrame;
    private SkyColours? _colours;
    private double _scale = 1;

    private sealed record StoneInSight(LaneStone Stone, double Place, Button Button, Ellipse Shape, TextBlock Label)
    {
        public LaneStone Stone { get; set; } = Stone;
    }

    public MemoryLane() => Children.AddRange([_picture, _stones, _puff]);

    /// <summary>A stone was pressed.</summary>
    public event Action<DateOnly>? Pressed;

    /// <summary>An arrow key was pressed on the stone of the day.</summary>
    public event Action<KeyEventArgs>? Stepped;

    /// <summary>The stone of the shown day, which has the keyboard for all of them, as in a list.</summary>
    internal Button? StoneOfTheDay => _inSight.Find(stone => stone.Stone.Day == _here?.Day)?.Button;

    /// <summary>Whether Puff is there at once, for someone who asked for less motion.</summary>
    public bool IsStill { get; set; }

    public double Scale
    {
        get => _scale;
        set
        {
            _scale = value;
            _picture.Scale = value;
            _puff.Width = PuffWidth * value;
            foreach (var stone in _inSight)
                PutDown(stone);
            Place();
        }
    }

    /// <summary>How much higher everything is than at the bottom of the page.</summary>
    public double Lift
    {
        get => _picture.Lift;
        set
        {
            _picture.Lift = value;
            Place();
        }
    }

    public void Paint(SkyColours colours)
    {
        _colours = colours;
        _picture.Colours = colours;
        foreach (var stone in _inSight)
            Paint(stone);
    }

    /// <param name="isWay">Whether Puff goes to the shown day, or stands there already.</param>
    public void Show(ImmutableArray<LaneStone> days, bool isWay)
    {
        _days = days;
        var before = _here;
        _here = days.FirstOrDefault(day => day.IsHere);
        if (_here is null)
        {
            Arrive();
            return;
        }

        if (before?.Day == _here.Day)
        {
            // Another day may have come or gone, while Puff stays or is on its way.
            ShowStones(from: _to);
            return;
        }

        if (before is null || !isWay || IsStill || TopLevel.GetTopLevel(this) is null)
        {
            _to = _here.Place * Lane.BetweenStones;
            _now = WalkMoment.StandingAt(_to);
            Arrive();
            return;
        }

        var from = _to;
        _to += Math.Clamp(_here.Place - before.Place, -LongestWayInStones, LongestWayInStones) * Lane.BetweenStones;
        ShowStones(from);
        _walk = new PuffWalk(_now, _to);
        _begun = null;
        AwaitFrame();
    }

    private void AwaitFrame()
    {
        if (_awaitsFrame || TopLevel.GetTopLevel(this) is not { } window)
            return;

        _awaitsFrame = true;
        window.RequestAnimationFrame(OnFrame);
    }

    // The time is that of the screen, and only counts from the first one on.
    private void OnFrame(TimeSpan time)
    {
        _awaitsFrame = false;
        if (_walk is not { } walk)
            return;

        _begun ??= time;
        _now = walk.At(time - _begun.Value);
        if (time - _begun.Value >= walk.Duration)
        {
            Arrive();
            return;
        }

        Place();
        AwaitFrame();
    }

    private void Arrive()
    {
        _walk = null;
        _now = WalkMoment.StandingAt(_to);
        ShowStones(from: _to);
        foreach (var stone in _inSight.Where(stone => !_days.Contains(stone.Stone)).ToList())
            TakeAway(stone);
        Place();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _awaitsFrame = false;
        Arrive();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Place();
    }

    // Where everything is at this moment. Moving what is drawn already is
    // lighter than a new layout for every frame.
    private void Place()
    {
        _picture.Camera = _now.Camera;
        var top = Bounds.Height - Lift - LanePicture.LaneHeight * Scale;
        _stones.RenderTransform = new TranslateTransform(Bounds.Width / 2 - _now.Camera * Scale, top);
        _puff.Stride = _walk is null ? null : _now.Stride;
        _puff.RenderTransform = new TranslateTransform(
            Bounds.Width / 2 + (_now.Place - _now.Camera - PuffWidth / 2) * Scale,
            top + (Lane.DepthAt(_now.Place) - _now.Above) * Scale - Puff.HeightAt(PuffWidth * Scale));
    }

    // The stones

    // A day far away is nearer here than it is in the diary, so its stones
    // would lie on those that Puff leaves. Until it is there, the first half of
    // the way keeps the old ones.
    private void ShowStones(double from)
    {
        foreach (var day in _days)
        {
            var place = _to + day.StepsAway * Lane.BetweenStones;
            if (_inSight.Find(stone => stone.Stone.Day == day.Day && Math.Abs(stone.Place - place) < 1) is { } known)
                known.Stone = day;
            else if (Math.Abs(place - _to) <= Math.Abs(place - from))
                Lay(day, place);
        }

        // Before the stone that has the keyboard stops taking it.
        if (_inSight.Find(stone => stone.Button.IsFocused)?.Button is { } left && StoneOfTheDay is { } here && here != left)
        {
            here.Focusable = true;
            here.Focus(left.Classes.Contains(":focus-visible") ? NavigationMethod.Tab : NavigationMethod.Unspecified);
        }

        foreach (var stone in _inSight)
            Describe(stone);
    }

    private void Lay(LaneStone day, double place)
    {
        foreach (var under in _inSight.Where(stone => Math.Abs(stone.Place - place) < Lane.BetweenStones / 2).ToList())
            TakeAway(under);

        var shape = new Ellipse();
        var label = new TextBlock();
        var button = new Button
        {
            Classes = { "stone" },
            Width = ButtonWidth,
            Content = new StackPanel { Children = { shape, label } },
        };
        var stone = new StoneInSight(day, place, button, shape, label);
        button.Click += (_, _) => Pressed?.Invoke(stone.Stone.Day);

        // From left to right, which is also the way the keyboard takes.
        var index = _inSight.Count(other => other.Place < place);
        _inSight.Insert(index, stone);
        _stones.Children.Insert(index, button);
        PutDown(stone);
        Paint(stone);
    }

    private void TakeAway(StoneInSight stone)
    {
        _inSight.Remove(stone);
        _stones.Children.Remove(stone.Button);
    }

    private void PutDown(StoneInSight stone)
    {
        (stone.Shape.Width, stone.Shape.Height) = (StoneWidth * Scale, StoneHeight * Scale);
        // Clear of the lane's edge.
        stone.Label.Margin = new Thickness(0, 14 * Scale, 0, 0);
        Canvas.SetLeft(stone.Button, stone.Place * Scale - ButtonWidth / 2);
        Canvas.SetTop(stone.Button, (Lane.DepthAt(stone.Place) - StoneHeight / 2) * Scale);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is { Handled: false, Key: Key.Left or Key.Right or Key.Up, KeyModifiers: KeyModifiers.None })
            Stepped?.Invoke(e);
    }

    // Only the days beside the shown one have their dates written out. The
    // others have them where the mouse or the keyboard is.
    private void Describe(StoneInSight stone)
    {
        var day = stone.Stone;
        var isKnown = _days.Contains(day);
        stone.Label.Text = day.Label;
        stone.Button.Classes.Set("here", isKnown && day.IsHere);
        stone.Button.Classes.Set("near", isKnown && Math.Abs(day.StepsAway) <= 1);
        stone.Button.Focusable = isKnown && day.IsHere;
        ToolTip.SetTip(stone.Button, day.IsHere ? null : WayTo(day));
        AutomationProperties.SetName(stone.Button, day.IsHere ? day.Label : $"{day.Label}. {day.Way}");
    }

    // With the key, on the two that have one.
    private static string WayTo(LaneStone day) => day.StepsAway switch
    {
        -1 => $"{day.Way} ({DiaryKeys.Written(DiaryKeys.EarlierDay)})",
        1 => $"{day.Way} ({DiaryKeys.Written(DiaryKeys.LaterDay)})",
        _ => day.Way,
    };

    // The one Puff stands on has the theme's own colour (Look.axaml).
    private void Paint(StoneInSight stone)
    {
        if (_colours is { } colours)
            stone.Button.Resources["StoneColour"] = new SolidColorBrush(Color.Parse(colours.Stone));
    }
}
