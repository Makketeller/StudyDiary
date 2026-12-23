// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The sheet an entry is written on. What a formatting button writes is
/// decided by <see cref="Formatting"/>; this puts it into the text box.
/// </summary>
public partial class WritingView : UserControl
{
    private bool _isPreviewWaiting;

    public WritingView()
    {
        InitializeComponent();

        // The button and its key are given together, so they cannot come to
        // mean different things.
        Offer(BoldButton, "Bold", Key.B, KeyModifiers.Control, Formatting.Bold);
        Offer(ItalicButton, "Italic", Key.I, KeyModifiers.Control, Formatting.Italic);
        Offer(HeadingButton, "Heading", Key.H, KeyModifiers.Control, Formatting.Heading);
        Offer(BulletsButton, "Bulleted list", Key.L, KeyModifiers.Control, Formatting.BulletList);
        Offer(NumbersButton, "Numbered list", Key.L, KeyModifiers.Control | KeyModifiers.Shift, Formatting.NumberedList);
        Offer(LinkButton, "Link", Key.K, KeyModifiers.Control, Formatting.Link);
        Offer(CodeButton, "Code", Key.E, KeyModifiers.Control, Formatting.Code);

        BodyBox.TextChanged += (_, _) => PreviewSoon();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(TitleBox);
    }

    // Typing goes before drawing: the preview waits until no key does, and is
    // then drawn once for all of them.
    private void PreviewSoon()
    {
        if (_isPreviewWaiting)
            return;

        _isPreviewWaiting = true;
        Dispatcher.UIThread.Post(() =>
        {
            _isPreviewWaiting = false;
            PreviewText.Text = BodyBox.Text;
            // Its new height is known once it has been laid out.
            Dispatcher.UIThread.Post(FollowInPreview, DispatcherPriority.Background);
        }, DispatcherPriority.Background);
    }

    // Keeps what is being written in sight. Where it is drawn is guessed from
    // how far into the text it is, so nothing moves while it is well in view.
    private void FollowInPreview()
    {
        var length = BodyBox.Text?.Length ?? 0;
        var page = Preview.Viewport.Height;
        if (length == 0 || Preview.Extent.Height <= page)
            return;

        var place = Preview.Extent.Height * BodyBox.CaretIndex / length;
        if (place < Preview.Offset.Y + page * 0.1 || place > Preview.Offset.Y + page * 0.9)
            Preview.Offset = new Vector(0, Math.Clamp(place - page / 2, 0, Preview.Extent.Height - page));
    }

    private void Offer(
        Button button, string name, Key key, KeyModifiers modifiers, Func<SelectedText, SelectedText> format)
    {
        var gesture = new KeyGesture(key, modifiers);
        ToolTip.SetTip(button, $"{name} ({gesture})");
        AutomationProperties.SetName(button, name);

        button.Click += (_, _) => Apply(format);
        BodyBox.KeyDown += (_, e) =>
        {
            if (e.Handled || !gesture.Matches(e))
                return;

            Apply(format);
            e.Handled = true;
        };
    }

    // Only the part that differs is typed over, as one step, so Ctrl+Z takes
    // back exactly what the button did.
    private void Apply(Func<SelectedText, SelectedText> format)
    {
        var old = BodyBox.Text ?? "";
        // A selection made backwards has its start after its end.
        var made = format(new(
            old,
            Math.Min(BodyBox.SelectionStart, BodyBox.SelectionEnd),
            Math.Max(BodyBox.SelectionStart, BodyBox.SelectionEnd)));

        var shorter = Math.Min(old.Length, made.Text.Length);
        var before = 0;
        while (before < shorter && old[before] == made.Text[before])
            before++;
        var after = 0;
        while (after < shorter - before && old[^(after + 1)] == made.Text[^(after + 1)])
            after++;

        BodyBox.Focus();
        BodyBox.SelectionStart = before;
        BodyBox.SelectionEnd = old.Length - after;
        BodyBox.SelectedText = made.Text[before..(made.Text.Length - after)];
        BodyBox.SelectionStart = made.Start;
        BodyBox.SelectionEnd = made.End;
    }
}
