// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Selectable text with links in it. Avalonia's own link is a button, which
/// would stand in a line as one piece and could not be selected or folded.
/// </summary>
public sealed class LinkedText : SelectableTextBlock
{
    private readonly record struct Link(int Start, int End, Uri Address);

    private readonly List<Link> _links = [];
    private Uri? _pressed;

    // With no background at all the pointer is only noticed right on the
    // letters, and a link is missed from just above them.
    public LinkedText() => Background = Brushes.Transparent;

    // Styled as the control it extends.
    protected override Type StyleKeyOverride => typeof(SelectableTextBlock);

    public void Show(IEnumerable<TextPiece> pieces)
    {
        var length = 0;
        foreach (var piece in pieces)
        {
            var run = new Run(piece.Text);
            if (piece.Style.HasFlag(TextStyle.Bold))
                run.Classes.Add("bold");
            if (piece.Style.HasFlag(TextStyle.Italic))
                run.Classes.Add("italic");
            if (piece.Style.HasFlag(TextStyle.Code))
                run.Classes.Add("code");
            if (piece.Address is not null)
            {
                run.Classes.Add("link");
                _links.Add(new(length, length + piece.Text.Length, piece.Address));
            }

            Inlines!.Add(run);
            length += piece.Text.Length;
        }
    }

    // In each of these the link is looked up first: the base class may change
    // the selection, and until the next layout there is then no text to find.

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var address = AddressAt(e.GetPosition(this));
        base.OnPointerMoved(e);

        // Where a link goes is said before it is clicked.
        if (address is null)
            ClearValue(CursorProperty);
        else
            Cursor = new Cursor(StandardCursorType.Hand);
        ToolTip.SetTip(this, address?.OriginalString);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        _pressed = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            ? AddressAt(e.GetPosition(this))
            : null;
        base.OnPointerPressed(e);
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    protected override async void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var released = AddressAt(e.GetPosition(this));
        base.OnPointerReleased(e);
        var pressed = _pressed;
        _pressed = null;

        // Dragging over a link selects its words and goes nowhere.
        if (pressed is null || SelectionStart != SelectionEnd || released != pressed)
            return;

        if (TopLevel.GetTopLevel(this) is { } window)
            await window.Launcher.LaunchUriAsync(pressed);
    }

    // By where the words are drawn. A hit test on the text would also do, but
    // Avalonia's says "inside" for the first line only (12.1.0, its source).
    private Uri? AddressAt(Point place)
    {
        var inText = place - new Point(Padding.Left, Padding.Top);
        return _links
            .FirstOrDefault(link => TextLayout
                .HitTestTextRange(link.Start, link.End - link.Start)
                .Any(line => line.Contains(inText)))
            .Address;
    }
}
