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
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The molecule being put together, in the middle and as large as there is room
/// for. A click takes the atom or bond that is nearest. What can be done with
/// it is up to <see cref="MoleculeViewModel"/>.
/// </summary>
public sealed class MoleculeCanvas : Control
{
    public static readonly StyledProperty<IBrush?> MarkProperty =
        AvaloniaProperty.Register<MoleculeCanvas, IBrush?>(nameof(Mark));

    public static readonly StyledProperty<IBrush?> MarkEdgeProperty =
        AvaloniaProperty.Register<MoleculeCanvas, IBrush?>(nameof(MarkEdge));

    // How long a bond is at most, and how much room there is around it all.
    private const double LongestBond = 52;
    private const double Room = 36;

    // How near a click has to be, in lengths of a bond.
    private const double AtomReach = 0.36;
    private const double BondReach = 0.3;

    private static readonly Cursor Hand = new(StandardCursorType.Hand);

    private MoleculeViewModel? _sheet;
    private MoleculeDrawing _drawing = new(Molecule.Empty);

    // What the mouse is over: an atom, a bond or neither.
    private (int? Atom, int? Bond) _under;

    /// <summary>What lies behind the atom or bond that is chosen.</summary>
    public IBrush? Mark
    {
        get => GetValue(MarkProperty);
        set => SetValue(MarkProperty, value);
    }

    public IBrush? MarkEdge
    {
        get => GetValue(MarkEdgeProperty);
        set => SetValue(MarkEdgeProperty, value);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as MoleculeViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Follow(null);
    }

    private void Follow(MoleculeViewModel? sheet)
    {
        if (_sheet is not null)
            _sheet.PropertyChanged -= OnSheetChanged;
        _sheet = sheet;
        if (sheet is null)
            return;

        sheet.PropertyChanged += OnSheetChanged;
        Draw(sheet.Molecule);
    }

    private void OnSheetChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MoleculeViewModel.Molecule))
            Draw(_sheet!.Molecule);
        InvalidateVisual();
    }

    private void Draw(Molecule molecule)
    {
        _drawing = new(molecule);
        _under = default;
        InvalidateVisual();
    }

    private (Point Origin, double Scale) Place()
    {
        var (width, height) = (_drawing.Right - _drawing.Left, _drawing.Bottom - _drawing.Top);
        var scale = Math.Max(1, Math.Min(LongestBond, Math.Min((Bounds.Width - 2 * Room) / width, (Bounds.Height - 2 * Room) / height)));
        return (new(
            (Bounds.Width - (_drawing.Left + _drawing.Right) * scale) / 2,
            (Bounds.Height - (_drawing.Top + _drawing.Bottom) * scale) / 2), scale);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        // Everywhere, so that a click beside the molecule is heard too.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (_sheet is not { IsEmpty: false } sheet)
            return;

        var (origin, scale) = Place();
        ShowMark(_under, null);
        ShowMark((sheet.Atom, sheet.Bond), MarkEdge);
        MoleculePicture.Draw(context, _drawing, TextElement.GetForeground(this), TextElement.GetFontFamily(this), origin, scale);

        void ShowMark((int? Atom, int? Bond) which, IBrush? edge)
        {
            var pen = edge is null ? null : new Pen(edge, 2);
            if (which.Atom is { } atom)
                context.DrawEllipse(Mark, pen, At(sheet.Molecule.Atoms[atom]), scale * 0.32, scale * 0.32);
            else if (which.Bond is { } bond)
                context.DrawLine(
                    new Pen(Mark, scale * 0.5, lineCap: PenLineCap.Round),
                    At(sheet.Molecule.Atoms[sheet.Molecule.Bonds[bond].From]), At(sheet.Molecule.Atoms[sheet.Molecule.Bonds[bond].To]));
        }

        Point At(MoleculeAtom atom) => new(origin.X + atom.X * scale, origin.Y + atom.Y * scale);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point(At(e));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Point(default);
    }

    private void Point((int? Atom, int? Bond) under)
    {
        if (_under == under)
            return;

        _under = under;
        Cursor = under == default ? Cursor.Default : Hand;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || _sheet is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        switch (At(e))
        {
            case (Atom: { } atom, _):
                _sheet.ChooseAtom(atom);
                break;
            case (_, Bond: { } bond):
                _sheet.ChooseBond(bond);
                break;
            default:
                _sheet.ChooseNothing();
                break;
        }

        e.Handled = true;
    }

    private (int? Atom, int? Bond) At(PointerEventArgs e)
    {
        if (_sheet is not { IsEmpty: false } sheet)
            return default;

        var (origin, scale) = Place();
        var place = e.GetPosition(this);
        return sheet.Molecule.NearestTo((place.X - origin.X) / scale, (place.Y - origin.Y) / scale, AtomReach, BondReach);
    }

    // Off the edge of the molecule the key goes on, to what can be added.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _sheet is null || e.KeyModifiers != KeyModifiers.None)
            return;

        e.Handled = e.Key switch
        {
            Key.Left => _sheet.ChooseBeside(-1, 0),
            Key.Right => _sheet.ChooseBeside(1, 0),
            Key.Up => _sheet.ChooseBeside(0, -1),
            Key.Down => _sheet.ChooseBeside(0, 1),
            _ => false,
        };
    }
}
