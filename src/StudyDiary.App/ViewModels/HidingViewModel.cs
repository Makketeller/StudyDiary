// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>What pressing the mouse somewhere on the figure would take hold of.</summary>
public enum Hold
{
    /// <summary>Nothing, so it would begin a new part.</summary>
    None,

    /// <summary>A part, to move it.</summary>
    Part,

    // A corner of the selected part, to pull it.
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>
/// Marking the parts of one figure that review will cover: draw a box, move
/// it, pull its corners, delete it. Everything is in percent of the figure
/// (<see cref="HiddenPart"/>). Made by a writing sheet, which learns of the
/// parts only when the user is done.
/// </summary>
public sealed class HidingViewModel : ViewModelBase
{
    // Smaller than this was a click whose hand shook.
    private const double SmallestSide = 0.5;

    private readonly Action<ImmutableArray<HiddenPart>> _done;
    private readonly Action _cancelled;
    private readonly Stack<ImmutableArray<HiddenPart>> _before = new();

    private ImmutableArray<HiddenPart> _parts;
    private int? _selected;

    // What moving the mouse does while its button is down, or null.
    private Func<double, double, HiddenPart>? _drag;

    // The part that keys are moving. All of that is one step to undo.
    private int? _nudged;
    private ImmutableArray<HiddenPart> _atPress;

    /// <param name="open">Opens the figure's file, or gives null when it is missing.</param>
    internal HidingViewModel(
        string label, Func<Stream?> open, ImmutableArray<HiddenPart> parts,
        Action<ImmutableArray<HiddenPart>> done, Action cancelled)
    {
        Label = label;
        Open = open;
        _parts = parts;
        _done = done;
        _cancelled = cancelled;
    }

    public string Label { get; }

    public Func<Stream?> Open { get; }

    public ImmutableArray<HiddenPart> Parts
    {
        get => _parts;
        private set => SetField(ref _parts, value);
    }

    /// <summary>Which of the parts can be pulled and deleted, or null.</summary>
    public int? Selected
    {
        get => _selected;
        private set
        {
            if (SetField(ref _selected, value))
                OnPropertyChanged(nameof(HasSelected));
        }
    }

    public bool HasSelected => Selected is not null;

    // The mouse

    /// <summary>
    /// What <see cref="Press"/> would take hold of there, for the mouse to show.
    /// </summary>
    public Hold HoldAt(double x, double y, double reachX, double reachY)
    {
        if (Selected is { } selected && OppositeCorner(Parts[selected], x, y, reachX, reachY) is var (fixedX, fixedY))
            return (fixedX == Parts[selected].Right, fixedY == Parts[selected].Bottom) switch
            {
                (true, true) => Hold.TopLeft,
                (false, true) => Hold.TopRight,
                (true, false) => Hold.BottomLeft,
                (false, false) => Hold.BottomRight,
            };

        return PartAt(x, y) is null ? Hold.None : Hold.Part;
    }

    /// <summary>
    /// Takes hold of a corner of the selected part, or of the part under the
    /// mouse, or begins a new one.
    /// </summary>
    /// <param name="reachX">How near a corner counts as on it.</param>
    /// <param name="reachY">The same down the figure, which has other proportions.</param>
    public void Press(double x, double y, double reachX, double reachY)
    {
        _atPress = Parts;
        _nudged = null;

        if (Selected is { } selected && OppositeCorner(Parts[selected], x, y, reachX, reachY) is var (fixedX, fixedY))
        {
            _drag = (toX, toY) => HiddenPart.Between(fixedX, fixedY, toX, toY);
            return;
        }

        Selected = PartAt(x, y);
        if (Selected is { } pressed)
        {
            var part = Parts[pressed];
            _drag = (toX, toY) => part.MovedTo(part.Left + toX - x, part.Top + toY - y);
            return;
        }

        _drag = (toX, toY) => HiddenPart.Between(x, y, toX, toY);
    }

    public void DragTo(double x, double y)
    {
        if (_drag is null)
            return;

        var part = _drag(x, y);
        // Never too small to be got hold of again.
        if (part.Width < SmallestSide || part.Height < SmallestSide)
            return;

        if (Selected is { } selected)
        {
            Parts = Parts.SetItem(selected, part);
            return;
        }

        Parts = Parts.Add(part);
        Selected = Parts.Length - 1;
    }

    public void Release()
    {
        if (_drag is null)
            return;

        _drag = null;
        if (!Parts.SequenceEqual(_atPress))
            _before.Push(_atPress);
    }

    // The last one drawn lies over the others.
    private int? PartAt(double x, double y)
    {
        for (var i = Parts.Length - 1; i >= 0; i--)
        {
            if (Parts[i].Contains(x, y))
                return i;
        }

        return null;
    }

    // The corner that stays where it is while the one under the mouse is
    // pulled, or null when none is.
    private static (double X, double Y)? OppositeCorner(
        HiddenPart part, double x, double y, double reachX, double reachY)
    {
        double? fixedX = Math.Abs(x - part.Left) <= reachX ? part.Right
            : Math.Abs(x - part.Right) <= reachX ? part.Left : null;
        double? fixedY = Math.Abs(y - part.Top) <= reachY ? part.Bottom
            : Math.Abs(y - part.Bottom) <= reachY ? part.Top : null;
        return fixedX is { } stayX && fixedY is { } stayY ? (stayX, stayY) : null;
    }

    // The buttons and keys

    /// <summary>
    /// A new box in the middle, to be moved to its place with the keys. It is
    /// never right over another, where it could not be seen.
    /// </summary>
    public void Add()
    {
        if (_drag is not null)
            return;

        var part = HiddenPart.Between(40, 44, 60, 56);
        while (Parts.Contains(part) && part.MovedTo(part.Left + 4, part.Top + 4) is var next && next != part)
            part = next;

        _before.Push(Parts);
        Parts = Parts.Add(part);
        Selected = Parts.Length - 1;
        _nudged = null;
    }

    /// <summary>Goes to the next box, and from the last to the first.</summary>
    public void SelectNext()
    {
        if (_drag is null && !Parts.IsEmpty)
            Selected = Selected is { } selected ? (selected + 1) % Parts.Length : 0;
    }

    /// <summary>Moves the selected box, in hundredths of the figure.</summary>
    public void MoveBy(double right, double down) =>
        Nudge(part => part.MovedTo(part.Left + right, part.Top + down));

    /// <summary>Makes the selected box wider and higher, or smaller.</summary>
    public void GrowBy(double right, double down) =>
        Nudge(part => HiddenPart.Between(
            part.Left, part.Top,
            Math.Max(part.Right + right, part.Left + SmallestSide), Math.Max(part.Bottom + down, part.Top + SmallestSide)));

    private void Nudge(Func<HiddenPart, HiddenPart> change)
    {
        if (Selected is not { } selected || _drag is not null || change(Parts[selected]) is var part && part == Parts[selected])
            return;

        if (_nudged != selected)
            _before.Push(Parts);
        _nudged = selected;
        Parts = Parts.SetItem(selected, part);
    }

    public void DeleteSelected()
    {
        if (Selected is not { } selected || _drag is not null)
            return;

        _before.Push(Parts);
        _nudged = null;
        Selected = null;
        Parts = Parts.RemoveAt(selected);
    }

    public void Undo()
    {
        if (_drag is not null || !_before.TryPop(out var before))
            return;

        _nudged = null;
        Selected = null;
        Parts = before;
    }

    public void Done() => _done(Parts);

    public void Cancel() => _cancelled();
}
