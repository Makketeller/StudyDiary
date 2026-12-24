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
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The sheet an entry or a log post is written on. What a formatting button writes is
/// decided by <see cref="Formatting"/>; this puts it into the text box.
/// </summary>
public partial class WritingView : UserControl
{
    private static readonly KeyGesture SymbolsKey = new(Key.M, KeyModifiers.Control);

    // An image on the clipboard has no name of its own.
    private const string PastedImageLabel = "Pasted image";

    private bool _isPreviewWaiting;
    private bool _isPastingText;

    // The one of the two boxes written in last: the buttons write there.
    // Searching for a symbol takes the focus from it, but not its cursor.
    private TextBox _box;

    // The text and cursor as the last symbol left them.
    private SelectedText? _afterSymbol;

    public WritingView()
    {
        InitializeComponent();
        _box = TitleBox;
        // Before the divider itself, which looks at the rows when it is pressed.
        Divider.AddHandler(PointerPressedEvent, (_, _) => ShareHeight(), RoutingStrategies.Tunnel);

        // The button and its key are given together, so they cannot come to
        // mean different things.
        Offer(BoldButton, "Bold", Key.B, KeyModifiers.Control, Formatting.Bold);
        Offer(ItalicButton, "Italic", Key.I, KeyModifiers.Control, Formatting.Italic);
        Offer(HeadingButton, "Heading", Key.H, KeyModifiers.Control, Formatting.Heading);
        Offer(BulletsButton, "Bulleted list", Key.L, KeyModifiers.Control, Formatting.BulletList);
        Offer(NumbersButton, "Numbered list", Key.L, KeyModifiers.Control | KeyModifiers.Shift, Formatting.NumberedList);
        Offer(LinkButton, "Link", Key.K, KeyModifiers.Control, Formatting.Link);
        // The key does what fits the text; the button lets the writer choose.
        OnKey(Label(CodeButton, "Code", Key.E, KeyModifiers.Control), box => Apply(box, Formatting.Code));
        CodeButton.Click += (_, _) => ShowCodeMenu();
        Offer(ImageButton, "Image", Key.I, KeyModifiers.Control | KeyModifiers.Shift, ChooseImages);

        TitleBox.PastingFromClipboard += PasteImages;
        BodyBox.PastingFromClipboard += PasteImages;

        ToolTip.SetTip(SymbolsButton, $"Symbols ({SymbolsKey})");
        AutomationProperties.SetName(SymbolsButton, "Symbols");
        // Opened or closed by hand, the text goes on where it was.
        SymbolsButton.Click += (_, _) => _box.Focus();
        SymbolPanel.Picked += Write;
        SymbolPanel.Left += () => _box.Focus();
        KeyDown += OnSheetKeyDown;

        foreach (var box in new[] { TitleBox, BodyBox })
        {
            box.GotFocus += (_, _) => WriteIn(box);
            box.KeyDown += OnTabKey;
            // Before the box itself writes the letter.
            box.AddHandler(TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
        }

        TitleBox.TextChanged += (_, _) => PreviewSoon();
        BodyBox.TextChanged += (_, _) => PreviewSoon();
        // An image just added is drawn later than the words around it.
        Preview.ScrollChanged += (_, e) =>
        {
            if (e.ExtentDelta.Y != 0)
                FollowInPreview();
        };
    }

    // The row over the text keeps room for a question, tags and a source, where
    // there is one to choose. A log post has only its day there.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Boxes.RowDefinitions[0].MinHeight = DataContext switch
        {
            WritingViewModel { LogDay: not null } => 0,
            WritingViewModel { Source.HasChoices: true } => 150,
            _ => 100,
        };

        // Asked for with each entry, before its images are drawn.
        PreviewTitle.HideParts = PreviewText.HideParts =
            DataContext is WritingViewModel { CanHideParts: true } writing ? writing.StartHiding : null;
        // What is hidden is asked for, so parts are hidden in the question.
        PreviewText.OnlyChangesHiddenParts = true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FocusOnce.Shown(() => TitleBox.IsEffectivelyVisible ? TitleBox : BodyBox);
    }

    // A selection outlives the search for a symbol to put around it, but there
    // is never one in both boxes.
    private void WriteIn(TextBox box)
    {
        if (_box != box)
            _box.ClearSelection();
        _box = box;
    }

    private void Write(Symbol symbol)
    {
        Apply(_box, text => FormulaWriting.Insert(text, symbol));
        _afterSymbol = TextIn(_box);
    }

    // A letter typed right after "\alpha" would become part of its name. Only
    // there: elsewhere someone may be typing a command by hand.
    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        var box = (TextBox)sender!;
        if (_afterSymbol is { } left && left == TextIn(box) && FormulaWriting.NeedsSpace(left, e.Text ?? ""))
            box.SelectedText = " ";
        _afterSymbol = null;
    }

    // From blank to blank and then out of the formula. Elsewhere, and with
    // Shift, the key goes through the sheet as usual.
    private static void OnTabKey(object? sender, KeyEventArgs e)
    {
        var box = (TextBox)sender!;
        if (e.Handled || e.Key != Key.Tab || e.KeyModifiers != KeyModifiers.None
            || FormulaWriting.ToNextBlank(TextIn(box)) is not { } next)
            return;

        box.ClearSelection();
        box.CaretIndex = next.Start;
        e.Handled = true;
    }

    // Opens the panel ready to search, and closes it from the search.
    private void OnSheetKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || !SymbolsKey.Matches(e) || DataContext is not WritingViewModel { Symbols: { } symbols, Hiding: null })
            return;

        e.Handled = true;
        if (symbols.IsOpen && SymbolPanel.IsKeyboardFocusWithin)
        {
            _box.Focus();
            symbols.IsOpen = false;
            return;
        }

        symbols.IsOpen = true;
        SymbolPanel.StartSearch();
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
            PreviewTitle.Text = TitleBox.Text;
            PreviewText.Text = BodyBox.Text;
            // Its new height is known once it has been laid out.
            Dispatcher.UIThread.Post(FollowInPreview, DispatcherPriority.Background);
        }, DispatcherPriority.Background);
    }

    // Keeps what is being written in sight. Where it is drawn is guessed from
    // how far into the text it is, so nothing moves while it is well in view.
    private void FollowInPreview()
    {
        var length = _box.Text?.Length ?? 0;
        var page = Preview.Viewport.Height;
        if (length == 0 || Preview.Extent.Height <= page)
            return;

        var drawn = _box == TitleBox ? PreviewTitle.Bounds : PreviewText.Bounds;
        var place = drawn.Top + drawn.Height * _box.CaretIndex / length;
        if (place < Preview.Offset.Y + page * 0.1 || place > Preview.Offset.Y + page * 0.9)
            Preview.Offset = new Vector(0, Math.Clamp(place - page / 2, 0, Preview.Extent.Height - page));
    }

    // Images

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void ChooseImages(TextBox box)
    {
        if (DataContext is WritingViewModel writing)
            Insert(box, await writing.ChooseImagesAsync(), writing);
    }

    // Looking at the clipboard has to be awaited and the text box does not
    // wait, so its own paste is always stopped, and asked for again when there
    // is only text.
    private async void PasteImages(object? sender, RoutedEventArgs e)
    {
        if (_isPastingText || DataContext is not WritingViewModel writing
            || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        var box = (TextBox)sender!;

        e.Handled = true;

        // Files first, since a file manager also offers their paths as text.
        var files = (await clipboard.TryGetFilesAsync())?.OfType<IStorageFile>().ToList();
        if (files is { Count: > 0 })
        {
            Insert(box, await writing.AddImagesAsync([.. files.Select(WindowFilePicker.ToNewImage)]), writing);
            return;
        }

        // Then text, since a word processor also offers a picture of it.
        if (await clipboard.TryGetTextAsync() is { Length: > 0 } text)
        {
            var pasted = await writing.WithOwnImagesAsync(text);
            if (pasted != text)
                Insert(box, pasted, writing);
            else
                PasteText(box);
            return;
        }

        using var bitmap = await clipboard.TryGetBitmapAsync();
        if (bitmap is null)
            return;

        var image = new MemoryStream();
        bitmap.Save(image, PngBitmapEncoderOptions.Default);
        image.Position = 0;
        Insert(box, await writing.AddImagesAsync([new(PastedImageLabel, () => Task.FromResult<Stream>(image))]), writing);
    }

    private void PasteText(TextBox box)
    {
        _isPastingText = true;
        try
        {
            box.Paste();
        }
        finally
        {
            _isPastingText = false;
        }
    }

    // Nothing when the sheet has gone over to another entry meanwhile.
    private void Insert(TextBox box, string? words, WritingViewModel writing)
    {
        if (words is not null && DataContext == writing)
            Apply(box, from => Formatting.Insert(from, words));
    }

    // Buttons

    private void Offer(
        Button button, string name, Key key, KeyModifiers modifiers, Func<SelectedText, SelectedText> format) =>
        Offer(button, name, key, modifiers, box => Apply(box, format));

    private void Offer(Button button, string name, Key key, KeyModifiers modifiers, Action<TextBox> act)
    {
        OnKey(Label(button, name, key, modifiers), act);
        button.Click += (_, _) => act(_box);
    }

    private static KeyGesture Label(Button button, string name, Key key, KeyModifiers modifiers)
    {
        var gesture = new KeyGesture(key, modifiers);
        ToolTip.SetTip(button, $"{name} ({gesture})");
        AutomationProperties.SetName(button, name);
        return gesture;
    }

    private void OnKey(KeyGesture gesture, Action<TextBox> act)
    {
        TitleBox.KeyDown += OnKeyDown;
        BodyBox.KeyDown += OnKeyDown;

        void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Handled || !gesture.Matches(e))
                return;

            act((TextBox)sender!);
            e.Handled = true;
        }
    }

    // Made anew each time, because it shows what the cursor stands in: the
    // block's language is ticked, and choosing it again takes the block away.
    private void ShowCodeMenu()
    {
        var menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        var current = Formatting.BlockLanguage(TextIn(_box));
        var known = CodeLanguage.Named(current);

        Add("Words in a line", isTicked: false, Formatting.CodeWords).IsEnabled = current is null;
        Add("Block without colours", current == "", text => Formatting.CodeBlock(text, ""));
        menu.Items.Add(new Separator());
        foreach (var language in CodeLanguage.All)
        {
            // Another name for the same language, such as "py", stays as typed.
            var name = language == known ? current! : language.Names[0];
            Add(language.Title, language == known, text => Formatting.CodeBlock(text, name));
        }

        menu.ShowAt(CodeButton);

        MenuItem Add(string words, bool isTicked, Func<SelectedText, SelectedText> format)
        {
            var item = new MenuItem { Header = words, ToggleType = MenuItemToggleType.CheckBox, IsChecked = isTicked };
            item.Click += (_, _) => Apply(_box, format);
            menu.Items.Add(item);
            return item;
        }
    }

    // From here on the question is as high as it is dragged, not as its text.
    // Shares rather than heights, so that both still fit in a smaller window.
    private void ShareHeight()
    {
        foreach (var row in new[] { Boxes.RowDefinitions[0], Boxes.RowDefinitions[2] })
            row.Height = new GridLength(row.ActualHeight, GridUnitType.Star);
        TitleBox.MaxHeight = double.PositiveInfinity;
    }

    // Only the part that differs is typed over, as one step, so Ctrl+Z takes
    // back exactly what the button did.
    private static void Apply(TextBox box, Func<SelectedText, SelectedText> format)
    {
        var from = TextIn(box);
        var old = from.Text;
        var made = format(from);

        var shorter = Math.Min(old.Length, made.Text.Length);
        var before = 0;
        while (before < shorter && old[before] == made.Text[before])
            before++;
        var after = 0;
        while (after < shorter - before && old[^(after + 1)] == made.Text[^(after + 1)])
            after++;

        // Two images can begin or end alike, and a selection takes in the whole
        // of one or nothing.
        var images = MarkdownReader.ImagesIn(old).ToList();
        before = ImagePlace.Outside(images, before, from: old.Length);
        after = old.Length - ImagePlace.Outside(images, old.Length - after, from: 0);

        box.Focus();
        box.SelectionStart = before;
        box.SelectionEnd = old.Length - after;
        box.SelectedText = made.Text[before..(made.Text.Length - after)];
        // The cursor at the start and the selection drawn from there, as when it
        // is made by hand. Anywhere else, the End and Home keys go wrong after it.
        box.CaretIndex = made.Start;
        box.SelectionEnd = made.End;
    }

    // A selection made backwards has its start after its end.
    private static SelectedText TextIn(TextBox box) => new(
        box.Text ?? "",
        Math.Min(box.SelectionStart, box.SelectionEnd),
        Math.Max(box.SelectionStart, box.SelectionEnd));
}
