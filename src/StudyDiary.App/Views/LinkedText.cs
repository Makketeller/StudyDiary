// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Selectable text with links and formulas in it. Avalonia's own link is a
/// button, which would stand in a line as one piece and could not be selected
/// or folded.
/// </summary>
public sealed class LinkedText : SelectableTextBlock
{
    // Something to say about some of the words while the pointer is on them.
    private readonly record struct Note(int Start, int End, string Says, Uri? Address);

    private readonly List<Note> _notes = [];
    // Where each formula stands. Drawn, it takes the place of one letter.
    private readonly List<(int Place, string Typed)> _formulas = [];
    private Uri? _pressed;
    // The link the keyboard is on, by its place among the notes.
    private int _chosen = -1;

    public LinkedText()
    {
        // With no background at all the pointer is only noticed right on the
        // letters, and a link is missed from just above them.
        Background = Brushes.Transparent;
        CopyingToClipboard += CopyAsTyped;
    }

    // Styled as the control it extends.
    protected override Type StyleKeyOverride => typeof(SelectableTextBlock);

    /// <param name="problem">The engine's own words, which may be none.</param>
    public static string CannotDraw(string? problem) =>
        $"This formula can't be drawn. {problem}".TrimEnd();

    public void Show(IEnumerable<TextPiece> pieces)
    {
        var length = 0;
        foreach (var piece in pieces)
        {
            string? problem = null;
            if (piece.Latex is not null
                && Formula.TryDraw(piece.Latex, isOnItsOwn: false, out problem) is { } formula)
            {
                Inlines!.Add(new InlineUIContainer(formula));
                Classes.Add("formulas");
                _formulas.Add((length, piece.Text));
                AddNote(length, 1, piece.Address);
                length++;
                continue;
            }

            var run = Words(piece);
            if (piece.Address is not null)
                run.Classes.Add("link");
            if (piece.Latex is not null)
            {
                run.Classes.Add("problem");
                _notes.Add(new(length, length + piece.Text.Length, CannotDraw(problem), null));
            }

            Inlines!.Add(run);
            AddNote(length, piece.Text.Length, piece.Address);
            length += piece.Text.Length;
        }
    }

    /// <summary>The words of a piece, in its style.</summary>
    internal static Run Words(TextPiece piece)
    {
        var run = new Run(piece.Text);
        if (piece.Style.HasFlag(TextStyle.Bold))
            run.Classes.Add("bold");
        if (piece.Style.HasFlag(TextStyle.Italic))
            run.Classes.Add("italic");
        if (piece.Style.HasFlag(TextStyle.Code))
            run.Classes.Add("code");
        return run;
    }

    private void AddNote(int start, int length, Uri? address)
    {
        if (address is not null)
        {
            _notes.Add(new(start, start + length, address.OriginalString, address));
            // The arrow keys pass other texts by (Look.axaml).
            XYFocus.SetNavigationModes(this, XYFocusNavigationModes.Keyboard);
        }
    }

    // With the keyboard: the arrow keys and Tab go to the text, sideways from
    // link to link, and Enter opens the one whose words are selected.

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional)
            ChooseLink(_notes.FindIndex(note => note.Address is not null));
    }

    private void ChooseLink(int note)
    {
        if (note < 0)
            return;

        _chosen = note;
        SelectionStart = _notes[note].Start;
        SelectionEnd = _notes[note].End;
    }

    private bool IsOnALink =>
        _chosen >= 0 && SelectionStart == _notes[_chosen].Start && SelectionEnd == _notes[_chosen].End;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || !IsOnALink)
            return;

        var next = e.Key switch
        {
            Key.Right => _notes.FindIndex(_chosen + 1, note => note.Address is not null),
            Key.Left => _notes.FindLastIndex(_chosen, _chosen, note => note.Address is not null),
            _ => -1,
        };
        if (e.Key is Key.Enter)
            Open(_notes[_chosen].Address!);
        else if (next >= 0)
            ChooseLink(next);
        else
            return;

        e.Handled = true;
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Open(Uri address)
    {
        if (TopLevel.GetTopLevel(this) is { } window)
            await OtherPrograms.OpenAsync(window, address);
    }

    // A formula is copied as it was written, so that it can be pasted into
    // another entry. An entry point, so it may be async void (ARCHITECTURE).
    private async void CopyAsTyped(object? sender, RoutedEventArgs e)
    {
        var start = Math.Min(SelectionStart, SelectionEnd);
        var copied = new StringBuilder(SelectedText);
        var inside = _formulas.Where(formula => formula.Place >= start && formula.Place < start + copied.Length).ToList();
        if (inside.Count == 0 || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        // From the last to the first, so that the places before stay right.
        e.Handled = true;
        foreach (var (place, typed) in inside.AsEnumerable().Reverse())
            copied.Remove(place - start, 1).Insert(place - start, typed);

        await clipboard.SetTextAsync(copied.ToString());
    }

    // In each of these the note is looked up first: the base class may change
    // the selection, and until the next layout there is then no text to find.

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var note = NoteAt(e.GetPosition(this));
        base.OnPointerMoved(e);

        // Where a link goes is said before it is clicked.
        if (note.Address is null)
            ClearValue(CursorProperty);
        else
            Cursor = new Cursor(StandardCursorType.Hand);
        ToolTip.SetTip(this, note.Says);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        _pressed = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            ? NoteAt(e.GetPosition(this)).Address
            : null;
        base.OnPointerPressed(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var released = NoteAt(e.GetPosition(this)).Address;
        base.OnPointerReleased(e);
        var pressed = _pressed;
        _pressed = null;

        // Dragging over a link selects its words and goes nowhere.
        if (pressed is null || SelectionStart != SelectionEnd || released != pressed)
            return;

        Open(pressed);
    }

    // By where the words are drawn. A hit test on the text would also do, but
    // Avalonia's says "inside" for the first line only (12.1.0, its source).
    private Note NoteAt(Point place)
    {
        var inText = place - new Point(Padding.Left, Padding.Top);
        return _notes.FirstOrDefault(note => TextLayout
            .HitTestTextRange(note.Start, note.End - note.Start)
            .Any(line => line.Contains(inText)));
    }
}
