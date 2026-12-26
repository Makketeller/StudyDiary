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
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Views;

/// <summary>
/// Reading a paper: its pages, and beside them the entry being written. This
/// keeps the scrolling and the view model's place in step, and says what the
/// keys do, which is what they do in a browser.
/// </summary>
public partial class ReaderView : UserControl
{
    // How long the pages must lie still before the place is written down.
    private readonly DispatcherTimer _still = new() { Interval = TimeSpan.FromSeconds(1) };

    private ReaderViewModel? _reader;

    // True while the pages are moved from here, which is no scrolling to follow.
    private bool _isMoving;

    // True from when the pages or their room change until they are laid out for it.
    private bool _awaitsFit;

    /// <summary>How far a line of the table of contents is pushed in.</summary>
    public static readonly IValueConverter Indent =
        new FuncValueConverter<int, Thickness>(depth => new(14 * Math.Min(depth, 5), 0, 0, 0));

    public ReaderView()
    {
        InitializeComponent();

        Label(ZoomOutButton, "Smaller (Ctrl+−)");
        Label(ZoomInButton, "Larger (Ctrl++)");
        Label(FitButton, "Fit the width (Ctrl+0)");
        Label(FindButton, "Find (Ctrl+F)");
        Label(PreviousButton, "The one before (Shift+Enter)");
        Label(NextButton, "The next one (Enter)");
        Label(StopButton, "Close (Esc)");
        Label(OutlineButton, "Table of contents (F4)");
        Label(CloseButton, "Close the paper (Ctrl+W)");
        Label(GoBackButton, "Back to where you were (Alt+Left)");
        AutomationProperties.SetName(PageBox, "Page");
        ToolTip.SetTip(PageBox, "Go to a page (Ctrl+G)");
        PasswordBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
                _reader?.Unlock();
        };
        PageBox.LostFocus += (_, _) => _reader?.GoToTypedPage();

        Pages.ParagraphPicked += (page, text, letter) => _reader?.PickAround(page, text, letter);
        Pages.LinkFollowed += Open;
        Pages.ClickedBesideText += text => _reader?.ClickBesideText(text);
        Pages.TextPicked += (page, text, range) => _reader?.PickText(page, text, range);
        Pages.MarkMoved += (page, area) => BringIntoSight(page, area);
        Pages.AreaPicked += (page, area) => _reader?.PickArea(page, area);

        Scroller.ScrollChanged += (_, _) => FollowTheScrolling();
        SizeChanged += (_, _) => MakeRoomForTheContents();
        Scroller.SizeChanged += (_, _) => FitTheRoomSoon();
        // Before the scroll viewer itself, which would scroll.
        Scroller.AddHandler(PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnKeyDownFirst, RoutingStrategies.Tunnel);

        _still.Tick += (_, _) =>
        {
            _still.Stop();
            RememberPlace();
        };
    }

    private static void Label(Button button, string name)
    {
        ToolTip.SetTip(button, name);
        AutomationProperties.SetName(button, name);
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void RememberPlace()
    {
        if (_reader is not null)
            await _reader.RememberPlaceAsync();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as ReaderViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _still.Stop();
        Follow(null);
    }

    private void Follow(ReaderViewModel? reader)
    {
        if (_reader is not null)
        {
            _reader.PropertyChanged -= OnReaderChanged;
            _reader.Writing.PropertyChanged -= OnWritingChanged;
            _reader.Shown -= BringIntoSight;
            _reader.Jumped -= Jump;
        }

        _reader = reader;
        if (reader is null)
        {
            Pages.Show(null);
            return;
        }

        reader.PropertyChanged += OnReaderChanged;
        reader.Writing.PropertyChanged += OnWritingChanged;
        reader.Shown += BringIntoSight;
        reader.Jumped += Jump;
        MakeRoomForTheContents();
        ShowDocument();
        // A PDF is often refused before there is a view to hear of it.
        FocusOnTheProblem();
    }

    private void OnReaderChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ReaderViewModel.Document):
                ShowDocument();
                break;

            case nameof(ReaderViewModel.FitsWidth):
                FitTheRoom();
                break;

            case nameof(ReaderViewModel.Found):
                Pages.Found = _reader!.Found.ToLookup(found => found.Page);
                break;

            case nameof(ReaderViewModel.Current):
                Pages.Current = _reader!.Current;
                break;

            case nameof(ReaderViewModel.Problem):
                FocusOnTheProblem();
                break;

            case nameof(ReaderViewModel.IsLocked) when _reader!.IsLocked:
                FocusOnce.Shown(PasswordBox);
                break;

            case nameof(ReaderViewModel.ShowsOutline):
                MakeRoomForTheContents();
                if (_reader!.ShowsOutline)
                    FocusOnce.Shown(WhereItIsInTheContents, NavigationMethod.Tab);
                else
                    Pages.Focus();
                break;

            case nameof(ReaderViewModel.IsFinding) when _reader!.IsFinding:
                FocusOnce.Shown(FindBox);
                break;

            case nameof(ReaderViewModel.IsFinding):
                Pages.Focus();
                break;
        }
    }

    // Without it no key reaches this view, not even the one that leaves it.
    private void FocusOnTheProblem()
    {
        if (_reader!.Problem is not null)
            FocusOnce.Shown(OpenElsewhereButton);
    }

    private Button? WhereItIsInTheContents()
    {
        var sections = Contents.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("section")).ToList();
        return sections.Find(button => button.Classes.Contains("here")) ?? sections.FirstOrDefault();
    }

    private void OnWritingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not nameof(PassageEntryViewModel.Passage))
            return;

        Pages.Picked = _reader!.Writing.Passage;
        if (Pages.Picked is null)
            Pages.Focus();
        else
            Writing.Begin();
    }

    // Where the pages are

    // With less than this, the pages between the contents and the entry would
    // be too small to read.
    private const double WideEnough = 1100;

    private void MakeRoomForTheContents() => Scroller.Margin =
        _reader is { ShowsOutline: true } && Bounds.Width >= WideEnough ? new Thickness(Contents.Width, 0, 0, 0) : default;

    private void ShowDocument()
    {
        Pages.Show(_reader!.Document);
        if (_reader.Document is null)
            return;

        FitTheRoomSoon();
        FocusOnce.Shown(Pages);
    }

    // Once the layout under way is done. Within it the scroll viewer can't
    // measure the pages anew, and would cut a place far down to how long they
    // were before.
    private void FitTheRoomSoon()
    {
        _awaitsFit = true;
        Dispatcher.UIThread.Post(FitTheRoom, DispatcherPriority.Loaded);
    }

    // The pages at their zoom, in the room there is, with the same place at
    // the top as before.
    private void FitTheRoom()
    {
        _awaitsFit = false;
        if (_reader is { } reader)
            LayOut(() => new Vector(Middle(), Pages.Layout!.HeightOf(reader.Place.Page, reader.Place.Down)));
    }

    private double Middle() => (Pages.Layout!.Width - Scroller.Viewport.Width) / 2;

    /// <param name="offset">Where to scroll to, asked once the pages lie anew.</param>
    private void LayOut(Func<Vector> offset)
    {
        var room = Scroller.Viewport.Width;
        if (_reader?.Document is not { } document || room <= 0)
            return;

        _isMoving = true;
        try
        {
            var zoom = _reader.Place.Zoom ?? PageLayout.ZoomToFit(document.Pages, room);
            Pages.LayOut(zoom, room);
            _reader.ShownZoom = zoom;
            // The offset cannot go past pages that are not laid out yet.
            Scroller.UpdateLayout();
            Scroller.Offset = offset();
            Scroller.UpdateLayout();
        }
        finally
        {
            _isMoving = false;
        }
    }

    private void FollowTheScrolling()
    {
        if (_isMoving || _awaitsFit || _reader is null || Pages.Layout is not { } layout)
            return;

        var (page, down) = layout.PlaceIn(Scroller.Offset.Y, Scroller.Viewport.Height);
        _reader.Place = _reader.Place with { Page = page, Down = down };
        _still.Stop();
        _still.Start();
    }

    // A page from its top, or a part of one in the middle of the window unless
    // it is well in view already.
    private void BringIntoSight(int page, PageRect? part)
    {
        if (Pages.Layout is not { } layout)
            return;

        if (part is null)
        {
            Scroller.Offset = Scroller.Offset.WithY(layout.PlaceOf(page).Top - PageLayout.Gap / 2);
            return;
        }

        var place = layout.PlaceOf(page, part.Value);
        var (view, window) = (Scroller.Offset, Scroller.Viewport);
        var x = place.Left >= view.X && place.Right <= view.X + window.Width
            ? view.X
            : place.Left - window.Width / 3;
        var y = place.Top >= view.Y + 64 && place.Bottom <= view.Y + window.Height - 64
            ? view.Y
            : place.Top - window.Height / 3;
        Scroller.Offset = new Vector(x, y);
    }

    // To a place in the paper, at the top of the window. Sideways only when the
    // page is wider than the window and what is meant is out of sight.
    private void Jump(ReadingPlace place, double? across)
    {
        if (Pages.Layout is not { } layout)
            return;

        var x = Scroller.Offset.X;
        if (across is { } point)
        {
            var left = layout.PlaceOf(place.Page, new PageRect(point, 0, point, 0)).Left;
            if (left < x || left > x + Scroller.Viewport.Width * 0.8)
                x = left - PageLayout.Gap;
        }

        Scroller.Offset = new Vector(x, layout.HeightOf(place.Page, place.Down));
        // What was chosen in contents that lie over the pages is under them.
        if (_reader is { ShowsOutline: true } && Bounds.Width < WideEnough)
            _reader.ToggleOutline();
        Pages.Focus();
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Open(PageLink link)
    {
        if (link.To is { } place)
            _reader?.GoTo(place);
        else if (link.Address is { } address && TopLevel.GetTopLevel(this) is { } window)
            await OtherPrograms.OpenAsync(window, address);
    }

    // Zooming. What is under the mouse stays there, as in a browser.

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.Delta.Y == 0)
            return;

        e.Handled = true;
        ZoomAround(e.GetPosition(Scroller), e.Delta.Y > 0);
    }

    private void ZoomAround(Point at, bool isLarger)
    {
        if (_reader is null || Pages.Layout is not { } before)
            return;

        var page = before.PageAt(Scroller.Offset.Y + at.Y);
        var point = before.PointOn(page, Scroller.Offset.X + at.X, Scroller.Offset.Y + at.Y);

        _reader.PropertyChanged -= OnReaderChanged; // laid out below, around the mouse
        if (isLarger)
            _reader.ZoomIn();
        else
            _reader.ZoomOut();
        _reader.PropertyChanged += OnReaderChanged;

        LayOut(() =>
        {
            var place = Pages.Layout!.PlaceOf(page, new PageRect(point.X, point.Y, point.X, point.Y));
            return new Vector(place.Left - at.X, place.Top - at.Y);
        });
        FollowTheScrolling();
    }

    // Keys. Those with Ctrl work everywhere, also while writing. The rest only
    // on the pages, since a box needs them itself.

    private void OnKeyDownFirst(object? sender, KeyEventArgs e)
    {
        // A figure whose parts are being hidden lies over all of it.
        if (_reader is not { Writing.Hiding: null } reader || e.Handled)
            return;

        // Without pages, as when a PDF is damaged or locked, there is nothing
        // to do but leave.
        e.Handled = reader.Document is null
            ? DoLeave(e, reader)
            : DoLeave(e, reader) || DoAnywhere(e, reader) || (Pages.IsFocused && DoOnThePages(e, reader));
    }

    private static bool DoLeave(KeyEventArgs pressed, ReaderViewModel reader)
    {
        if (pressed is not { Key: Key.W, KeyModifiers: KeyModifiers.Control })
            return false;

        reader.Close();
        return true;
    }

    private bool DoAnywhere(KeyEventArgs pressed, ReaderViewModel reader)
    {
        switch (pressed)
        {
            case { Key: Key.F4, KeyModifiers: KeyModifiers.None }:
                reader.ToggleOutline();
                return true;

            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None } when Contents.IsKeyboardFocusWithin:
                reader.ToggleOutline();
                return true;

            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None } when Pages.HasMark:
                Pages.ClearMark();
                return true;

            case { Key: Key.Left, KeyModifiers: KeyModifiers.Alt }:
                reader.GoBack();
                return true;

            case { Key: Key.G, KeyModifiers: KeyModifiers.Control }:
                FocusOnce.Shown(() => { PageBox.SelectAll(); return PageBox; });
                return true;

            // Leaving the box is what goes to the page.
            case { Key: Key.Enter, KeyModifiers: KeyModifiers.None } when PageBox.IsFocused:
                Pages.Focus();
                return true;

            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None } when PageBox.IsFocused:
                reader.TypedPage = "";
                Pages.Focus();
                return true;

            case { KeyModifiers: KeyModifiers.Control, Key: Key.F }:
                reader.StartFinding();
                FocusOnce.Shown(() => { FindBox.SelectAll(); return FindBox; });
                return true;

            case { Key: Key.Add or Key.OemPlus } when pressed.KeyModifiers.HasFlag(KeyModifiers.Control):
                reader.ZoomIn();
                return true;

            case { KeyModifiers: KeyModifiers.Control, Key: Key.Subtract or Key.OemMinus }:
                reader.ZoomOut();
                return true;

            case { KeyModifiers: KeyModifiers.Control, Key: Key.D0 or Key.NumPad0 }:
                reader.FitWidth();
                return true;

            // Where nothing is selected, what is picked on the page is meant.
            case { KeyModifiers: KeyModifiers.Control, Key: Key.C }
                when !HasSelection() && reader.Writing.Passage?.Text is { } text:
                Copy(text);
                return true;

            case { Key: Key.Enter, KeyModifiers: KeyModifiers.None } when FindBox.IsFocused:
                reader.FindNext();
                return true;

            case { Key: Key.Enter, KeyModifiers: KeyModifiers.Shift } when FindBox.IsFocused:
                reader.FindPrevious();
                return true;

            // One thing at a time, and never the reader itself: words typed
            // beside it would be out of sight.
            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None } when reader.IsFinding:
                reader.StopFinding();
                return true;

            case { Key: Key.Escape, KeyModifiers: KeyModifiers.None } when reader.Writing.HasPassage:
                reader.Writing.Cancel();
                return true;

            default:
                return false;
        }
    }

    private bool HasSelection() =>
        TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() switch
        {
            TextBox box => box.SelectionStart != box.SelectionEnd,
            SelectableTextBlock text => text.SelectionStart != text.SelectionEnd,
            _ => false,
        };

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Copy(string text)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            await clipboard.SetTextAsync(text);
    }

    private bool DoOnThePages(KeyEventArgs pressed, ReaderViewModel reader)
    {
        const double Line = 60;
        // A little of what was last read stays in sight.
        var window = Scroller.Viewport.Height * 0.9;

        switch (pressed.Key, pressed.KeyModifiers)
        {
            case (Key.Left or Key.Right or Key.Up or Key.Down, KeyModifiers.None or KeyModifiers.Shift) when Pages.HasBox:
                Pages.NudgeBox(
                    right: pressed.Key switch { Key.Left => -1, Key.Right => 1, _ => 0 },
                    down: pressed.Key switch { Key.Up => -1, Key.Down => 1, _ => 0 },
                    isSize: pressed.KeyModifiers == KeyModifiers.Shift);
                return true;
            case (Key.Down or Key.Up, KeyModifiers.Shift):
                Pages.MarkParagraph(isNext: pressed.Key == Key.Down);
                return true;
            case (Key.N, KeyModifiers.None):
                Pages.MarkBox();
                return true;
            case (Key.Enter, KeyModifiers.None) when Pages.HasMark:
                Pages.TakeMark();
                return true;
            case (Key.Down, KeyModifiers.None):
                ScrollBy(0, Line);
                return true;
            case (Key.Up, KeyModifiers.None):
                ScrollBy(0, -Line);
                return true;
            // Sideways while there is something there, and otherwise a page on.
            case (Key.Right, KeyModifiers.None) when Pages.Bounds.Width > Scroller.Viewport.Width + 1:
                ScrollBy(Line, 0);
                return true;
            case (Key.Left, KeyModifiers.None) when Pages.Bounds.Width > Scroller.Viewport.Width + 1:
                ScrollBy(-Line, 0);
                return true;
            case (Key.Right, KeyModifiers.None):
                reader.GoToPage(reader.Page + 1);
                return true;
            case (Key.Left, KeyModifiers.None):
                reader.GoToPage(reader.Page - 1);
                return true;
            case (Key.PageDown or Key.Space, KeyModifiers.None):
                ScrollBy(0, window);
                return true;
            case (Key.PageUp, KeyModifiers.None) or (Key.Space, KeyModifiers.Shift):
                ScrollBy(0, -window);
                return true;
            case (Key.Home, _):
                reader.GoToPage(1);
                return true;
            case (Key.End, _):
                Scroller.ScrollToEnd();
                return true;
            default:
                return false;
        }
    }

    private void ScrollBy(double x, double y) => Scroller.Offset += new Vector(x, y);
}
