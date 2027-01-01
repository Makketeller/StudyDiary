// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The sheet an entry or a log post is written on. What a formatting button writes is
/// decided by <see cref="Formatting"/>; this puts it into the text box.
/// </summary>
public partial class WritingView : UserControl
{
    // The bar with the names of its tools, and Puff beside it.
    private const double RoomForNames = 900;

    // The bar without them, and Puff.
    private const double RoomForPuff = 690;

    private static readonly KeyGesture SymbolsKey = new(Key.M, KeyModifiers.Control);
    private static readonly KeyGesture ConstantsKey = new(Key.C, KeyModifiers.Control | KeyModifiers.Shift);

    private bool _isPreviewWaiting;

    // The one of the two boxes written in last: the buttons write there.
    // Searching for a symbol takes the focus from it, but not its cursor.
    private TextBox _box;
    private WritingViewModel? _sheet;

    // The text and cursor as the last symbol or constant left them.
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
        OnKey(Label(CodeButton, "Code", Key.E, KeyModifiers.Control), box => TextEditing.Apply(box, Formatting.Code));
        CodeButton.Click += (_, _) => ShowCodeMenu();
        Offer(ImageButton, "Image", Key.I, KeyModifiers.Control | KeyModifiers.Shift, ChooseImages);
        Offer(ScreenshotButton, "Screenshot of a part of the screen", Key.S, KeyModifiers.Control | KeyModifiers.Shift, TakeScreenshot);

        Offer(GraphButton, "Graph", Key.G, KeyModifiers.Control, StartGraph);
        Offer(MoleculeButton, "Molecule", Key.M, KeyModifiers.Control | KeyModifiers.Shift, StartMolecule);

        ImagePasting.AddTo(TitleBox);
        ImagePasting.AddTo(BodyBox);
        ImagePasting.TakeDropsOn(this, TitleBox, BodyBox);

        foreach (var (button, name, key) in new[] { (SymbolsButton, "Symbols", SymbolsKey), (ConstantsButton, "Constants", ConstantsKey) })
        {
            ToolTip.SetTip(button, $"{name} ({key})");
            AutomationProperties.SetName(button, name);
            // Opened or closed by hand, the text goes on where it was.
            button.Click += (_, _) => _box.Focus();
        }

        SymbolPanel.Picked += Write;
        SymbolPanel.Left += () => _box.Focus();
        ConstantPanel.Picked += Write;
        ConstantPanel.Left += () => _box.Focus();
        // Without its names the bar still fits beside a panel in the smallest window,
        // where Puff steps aside for it.
        BarRoom.SizeChanged += (_, e) =>
        {
            FormatBar.Classes.Set("narrow", e.NewSize.Width < RoomForNames);
            PuffPlace.IsVisible = e.NewSize.Width >= RoomForPuff;
        };
        ZoomKeys.HearWheel(TitleBox, () => Zoom?.Question);
        ZoomKeys.HearWheel(BodyBox, () => Zoom?.Answer);
        ZoomKeys.HearWheel(Preview, () => Zoom?.Preview);
        KeyDown += OnSheetKeyDown;
        SaveKeys.AddTo(this, SaveButton);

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
        var sheet = DataContext as WritingViewModel;
        Follow(sheet);
        PreviewTitle.ChangeMolecule = PreviewText.ChangeMolecule = sheet is null ? null : sheet.ChangeMolecule;
        PreviewTitle.ChangeGraph = PreviewText.ChangeGraph = sheet is null ? null : sheet.ChangeGraph;
        // What is hidden is asked for, so parts are hidden in the question.
        PreviewText.OnlyChangesHiddenParts = true;
    }

    // The sheet of a new entry outlives this view of it.
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Follow(null);
    }

    private void Follow(WritingViewModel? sheet)
    {
        if (_sheet is not null)
            _sheet.PropertyChanged -= OnSheetChanged;
        _sheet = sheet;
        if (sheet is not null)
            sheet.PropertyChanged += OnSheetChanged;
    }

    // What lay over the sheet has closed, and took the keyboard with it.
    private void OnSheetChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WritingViewModel.IsCoveredBySheet) && _sheet is { IsCoveredBySheet: false })
            FocusOnce.Shown(() => IsKeyboardFocusWithin ? null : _box);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // After the words of an edit, not before them.
        FocusOnce.Shown(() =>
        {
            var box = TitleBox.IsEffectivelyVisible ? TitleBox : BodyBox;
            box.CaretIndex = box.Text?.Length ?? 0;
            return box;
        });
    }

    private WritingZoom? Zoom => (DataContext as WritingViewModel)?.Zoom;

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
        TextEditing.Apply(_box, text => FormulaWriting.Insert(text, symbol));
        _afterSymbol = TextEditing.TextIn(_box);
    }

    private void Write(Constant constant)
    {
        var isRounded = DataContext is not WritingViewModel { Constants.IsRounded: false };
        TextEditing.Apply(_box, text => FormulaWriting.Insert(text, constant, isRounded));
        _afterSymbol = TextEditing.TextIn(_box);
    }

    // A letter typed right after "\alpha" would become part of its name, and a
    // digit right after a constant would end its being a formula. Only
    // there: elsewhere someone may be typing a command by hand.
    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        var box = (TextBox)sender!;
        if (_afterSymbol is { } left && left == TextEditing.TextIn(box) && FormulaWriting.NeedsSpace(left, e.Text ?? ""))
            box.SelectedText = " ";
        _afterSymbol = null;
    }

    // From blank to blank and then out of the formula. Elsewhere, and with
    // Shift, the key goes through the sheet as usual.
    private static void OnTabKey(object? sender, KeyEventArgs e)
    {
        var box = (TextBox)sender!;
        if (e.Handled || e.Key != Key.Tab || e.KeyModifiers != KeyModifiers.None
            || FormulaWriting.ToNextBlank(TextEditing.TextIn(box)) is not { } next)
            return;

        box.ClearSelection();
        box.CaretIndex = next.Start;
        e.Handled = true;
    }

    private void OnSheetKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || DataContext is not WritingViewModel { IsCoveredBySheet: false } writing)
            return;

        if (SymbolsKey.Matches(e))
            Toggle(SymbolPanel, writing.Symbols.IsOpen, isOpen => writing.Symbols.IsOpen = isOpen, SymbolPanel.StartSearch);
        else if (ConstantsKey.Matches(e))
            Toggle(ConstantPanel, writing.Constants.IsOpen, isOpen => writing.Constants.IsOpen = isOpen, ConstantPanel.StartSearch);
        else if (e is { Key: Key.Escape, KeyModifiers: KeyModifiers.None })
            LeaveBy(writing);
        else if (ZoomKeys.Do(e, KeyModifiers.Control, writing.Zoom)
            || ZoomKeys.Do(e, KeyModifiers.Alt, _box == TitleBox ? writing.Zoom.Question : writing.Zoom.Answer))
        {
        }
        else
            return;

        e.Handled = true;
    }

    // A slip of the finger must not cost what was written. Where Cancel would
    // throw it away, the key only goes to that button, and Enter presses it.
    private void LeaveBy(WritingViewModel writing)
    {
        if (writing.CancelLosesWords)
            CancelButton.Focus(NavigationMethod.Tab);
        else
            writing.Cancel();
    }

    // Opens the panel ready to search, and closes it from the search.
    private void Toggle(Control panel, bool isOpen, Action<bool> open, Action startSearch)
    {
        if (isOpen && panel.IsKeyboardFocusWithin)
        {
            _box.Focus();
            open(false);
            return;
        }

        open(true);
        startSearch();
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
        var place = PreviewPage.Zoom * (drawn.Top + drawn.Height * _box.CaretIndex / length);
        if (place < Preview.Offset.Y + page * 0.1 || place > Preview.Offset.Y + page * 0.9)
            Preview.Offset = new Vector(0, Math.Clamp(place - page / 2, 0, Preview.Extent.Height - page));
    }

    // Images

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void ChooseImages(TextBox box)
    {
        if (DataContext is WritingViewModel writing)
            ImagePasting.Insert(box, await writing.ChooseImagesAsync(), writing);
    }

    // The same.
    private async void TakeScreenshot(TextBox box)
    {
        if (DataContext is not WritingViewModel writing)
            return;

        ImagePasting.Insert(box, await writing.TakeScreenshotAsync(), writing);
        // The window was gone meanwhile, and the keyboard with it.
        box.Focus();
    }

    // Molecules and graphs

    private void StartMolecule(TextBox box) => (DataContext as WritingViewModel)?.StartMolecule(WriterIn(box));

    private void StartGraph(TextBox box) => (DataContext as WritingViewModel)?.StartGraph(WriterIn(box));

    // The cursor is where it was, but no selection is typed over.
    private Action<string> WriterIn(TextBox box)
    {
        var writing = DataContext;
        return words =>
        {
            if (box.DataContext == writing)
                TextEditing.Apply(box, text => Formatting.Insert(text with { Start = text.End }, words));
        };
    }

    // Buttons

    private void Offer(
        Button button, string name, Key key, KeyModifiers modifiers, Func<SelectedText, SelectedText> format) =>
        Offer(button, name, key, modifiers, box => TextEditing.Apply(box, format));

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
        var current = Formatting.BlockLanguage(TextEditing.TextIn(_box));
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
            item.Click += (_, _) => TextEditing.Apply(_box, format);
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
}
