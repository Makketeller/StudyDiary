// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// The pages of a PDF under each other, for inside a ScrollViewer. One control
/// and not one for each page, since a thesis has hundreds: it draws those in
/// view, and has the engine make pictures of only those.
/// </summary>
public sealed class PaperPages : Control
{
    // A page larger than this is drawn only where it is in view, or a strong
    // zoom would take gigabytes.
    private const double MostPixels = 12_000_000;

    // How far a press may move and still be a click.
    private const double Slip = 4;

    // The page stays white in every theme, so what lies on it has colours of
    // its own that can be read through (DESIGN §10).
    private static readonly IBrush Paper = Brushes.White;
    private static readonly IBrush PickedFill = new SolidColorBrush(Color.FromArgb(70, 40, 120, 220)).ToImmutable();
    private static readonly IPen PickedEdge = new Pen(new SolidColorBrush(Color.FromRgb(30, 100, 200)), 2).ToImmutable();
    private static readonly IBrush FoundFill = new SolidColorBrush(Color.FromArgb(90, 255, 200, 0)).ToImmutable();
    private static readonly IBrush CurrentFill = new SolidColorBrush(Color.FromArgb(150, 255, 130, 0)).ToImmutable();

    private static readonly Cursor OverText = new(StandardCursorType.Ibeam);
    private static readonly Cursor OverPaper = new(StandardCursorType.Cross);
    private static readonly Cursor OverLink = new(StandardCursorType.Hand);

    private readonly Dictionary<int, Picture> _pictures = [];
    private readonly Dictionary<int, PageText> _texts = [];
    private readonly Dictionary<int, ImmutableArray<PageLink>> _links = [];
    private CancellationTokenSource _leaving = new();

    private IPdfDocument? _document;
    private PageLayout? _layout;
    private Rect _view;
    private double _zoom = 1;
    private double _room;

    private Press? _press;

    /// <param name="Of">The part of the page it shows.</param>
    /// <param name="Scale">Pixels for each unit on screen.</param>
    private sealed record Picture(PageRect Of, double Zoom, double Scale, CancellationTokenSource Drawing)
    {
        public WriteableBitmap? Bitmap { get; set; }

        // What was there before, shown until this one is ready.
        public (PageRect Of, WriteableBitmap Bitmap)? Before { get; set; }
    }

    private sealed record Press(int Page, PagePoint From, Point At, int? Letter)
    {
        public bool HasMoved { get; set; }

        public PagePoint To { get; set; }
    }

    public PaperPages()
    {
        Focusable = true;
        FocusAdorner = null;
        ClipToBounds = true;
        EffectiveViewportChanged += OnViewportChanged;
    }

    /// <summary>A paragraph is clicked.</summary>
    internal event Action<int, PageText, int>? ParagraphPicked;

    /// <summary>A click where no letter is, told with the page's text.</summary>
    internal event Action<PageText>? ClickedBesideText;

    /// <summary>Some text is dragged over.</summary>
    internal event Action<int, PageText, TextRange>? TextPicked;

    /// <summary>A link is clicked.</summary>
    internal event Action<PageLink>? LinkFollowed;

    /// <summary>A box is drawn.</summary>
    internal event Action<int, PageRect>? AreaPicked;

    internal PageLayout? Layout => _layout;

    /// <summary>What is lit up: the passage picked, and the words found.</summary>
    internal Passage? Picked { get; set { field = value; InvalidateVisual(); } }

    internal ILookup<int, FoundWords>? Found { get; set { field = value; InvalidateVisual(); } }

    internal FoundWords? Current { get; set { field = value; InvalidateVisual(); } }

    // Laying out

    internal void Show(IPdfDocument? document)
    {
        LetGo();
        _document = document;
        LayOut();
    }

    /// <summary>Lays the pages out anew when the zoom or the room for them changes.</summary>
    internal void LayOut(double zoom, double room)
    {
        if (zoom == _zoom && room == _room && _layout is not null)
            return;

        (_zoom, _room) = (zoom, room);
        LayOut();
    }

    private void LayOut()
    {
        _layout = _document is null ? null : new PageLayout(_document.Pages, _zoom, _room);
        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize) =>
        _layout is null ? default : new(_layout.Width, _layout.Height);

    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        _view = e.EffectiveViewport;
        FetchWhatIsInView();
        InvalidateVisual();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _leaving = new CancellationTokenSource();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _leaving.Cancel();
        LetGo();
    }

    private void LetGo()
    {
        foreach (var page in _pictures.Keys.ToList())
            Drop(page);
        _texts.Clear();
        _links.Clear();
        _press = null;
    }

    // Pictures of the pages

    private double PixelsAUnit => TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;

    // The pages in view, and those just outside, which come next.
    private void FetchWhatIsInView()
    {
        if (_layout is null || _document is null || _view.Height <= 0)
            return;

        var first = _layout.PageAt(_view.Top);
        var last = _layout.PageAt(_view.Bottom);
        foreach (var page in _pictures.Keys.Where(page => page < first - 1 || page > last + 1).ToList())
            Drop(page);

        // The engine does one at a time, so those in view are asked for first.
        for (var page = first; page <= last; page++)
            Fetch(page);
        if (last < _document.Pages.Length)
            Fetch(last + 1);
        if (first > 1)
            Fetch(first - 1);
    }

    private void Fetch(int page)
    {
        var of = PartToDraw(page);
        var scale = PixelsAUnit;
        if (of.Width <= 0 || of.Height <= 0)
            return;

        var old = _pictures.GetValueOrDefault(page);
        if (old is not null && old.Zoom == _zoom && old.Scale == scale && Covers(old.Of, page))
            return;

        old?.Drawing.Cancel();
        var picture = new Picture(of, _zoom, scale, CancellationTokenSource.CreateLinkedTokenSource(_leaving.Token))
        {
            Before = old?.Bitmap is { } bitmap ? (old.Of, bitmap) : old?.Before,
        };
        _pictures[page] = picture;
        Draw(page, picture);
        if (!_texts.ContainsKey(page))
            ReadTextAndLinks(page);
    }

    // The whole page, or when that is too large what is in view of it, with
    // half a window more on each side to scroll into.
    private PageRect PartToDraw(int page)
    {
        var size = _document!.Pages[page - 1];
        var place = _layout!.PlaceOf(page);
        return place.Width * place.Height * PixelsAUnit * PixelsAUnit <= MostPixels
            ? new(0, 0, size.Width, size.Height)
            : InView(page, _view.Inflate(new Thickness(_view.Width / 2, _view.Height / 2)));
    }

    private bool Covers(PageRect drawn, int page)
    {
        var inView = InView(page, _view);
        return inView.Width <= 0 || inView.Height <= 0
            || (drawn.Left <= inView.Left && drawn.Top <= inView.Top
                && drawn.Right >= inView.Right && drawn.Bottom >= inView.Bottom);
    }

    private PageRect InView(int page, Rect view)
    {
        var from = _layout!.PointOn(page, view.Left, view.Top);
        var to = _layout.PointOn(page, view.Right, view.Bottom);
        return new PageRect(from.X, from.Y, to.X, to.Y).Within(_document!.Pages[page - 1]);
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void Draw(int page, Picture picture)
    {
        var place = _layout!.PlaceOf(page, picture.Of);
        var bitmap = new WriteableBitmap(
            new PixelSize(
                Math.Max(1, (int)Math.Round(place.Width * picture.Scale)),
                Math.Max(1, (int)Math.Round(place.Height * picture.Scale))),
            new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        try
        {
            using (var pixels = bitmap.Lock())
            {
                await _document!.DrawAsync(
                    page, picture.Of,
                    new Pixels(pixels.Address, pixels.Size.Width, pixels.Size.Height, pixels.RowBytes),
                    picture.Drawing.Token);
            }
        }
        catch (OperationCanceledException)
        {
            bitmap.Dispose();
            return;
        }

        if (_pictures.GetValueOrDefault(page) != picture)
        {
            bitmap.Dispose();
            return;
        }

        picture.Bitmap = bitmap;
        picture.Before?.Bitmap.Dispose();
        picture.Before = null;
        InvalidateVisual();
    }

    // Megabytes each, so they go at once and do not wait for the garbage
    // collector.
    private void Drop(int page)
    {
        if (!_pictures.Remove(page, out var picture))
            return;

        picture.Drawing.Cancel();
        picture.Bitmap?.Dispose();
        picture.Before?.Bitmap.Dispose();
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void ReadTextAndLinks(int page)
    {
        try
        {
            var document = _document!;
            var text = await document.ReadTextAsync(page, _leaving.Token);
            if (document == _document)
                _texts[page] = text;
            var links = await document.ReadLinksAsync(page, _leaving.Token);
            if (document == _document)
                _links[page] = links;
        }
        catch (OperationCanceledException)
        {
        }
    }

    // Drawing

    public override void Render(DrawingContext context)
    {
        if (_layout is null || _document is null)
            return;

        // Something to hit: a control is only pressed where it has drawn.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

        var last = _layout.PageAt(_view.Bottom);
        for (var page = _layout.PageAt(_view.Top); page <= last; page++)
        {
            context.FillRectangle(Paper, ToRect(_layout.PlaceOf(page)));
            if (_pictures.GetValueOrDefault(page) is { } picture)
            {
                if (picture.Bitmap is { } bitmap)
                    Draw(context, page, picture.Of, bitmap);
                else if (picture.Before is { } before)
                    Draw(context, page, before.Of, before.Bitmap);
            }

            foreach (var found in Found?[page] ?? [])
                Fill(context, found == Current ? CurrentFill : FoundFill, page, found.Places);
            if (Picked is { } picked)
            {
                Fill(context, PickedFill, page, picked.Marks.Where(mark => mark.Page == page).Select(mark => mark.Area));
                foreach (var area in picked.Areas.Where(area => picked.Text is null && area.Page == page))
                    context.DrawRectangle(PickedEdge, ToRect(_layout.PlaceOf(page, area.Area)));
            }

            if (_press is { HasMoved: true } press && press.Page == page)
                DrawDragging(context, press);
        }
    }

    private void Draw(DrawingContext context, int page, PageRect of, Bitmap bitmap) =>
        context.DrawImage(bitmap, new Rect(bitmap.Size), Aligned(ToRect(_layout!.PlaceOf(page, of)), bitmap));

    // On whole pixels when it is the right size: half a pixel off, every
    // letter would blur.
    private Rect Aligned(Rect place, Bitmap bitmap)
    {
        var scale = PixelsAUnit;
        var isRightSize = Math.Abs(place.Width * scale - bitmap.PixelSize.Width) < 1
            && Math.Abs(place.Height * scale - bitmap.PixelSize.Height) < 1;
        return isRightSize
            ? new(
                Math.Round(place.X * scale) / scale, Math.Round(place.Y * scale) / scale,
                bitmap.PixelSize.Width / scale, bitmap.PixelSize.Height / scale)
            : place;
    }

    private void DrawDragging(DrawingContext context, Press press)
    {
        if (RangeOf(press) is { } range)
            Fill(context, PickedFill, press.Page, _texts[press.Page].PlacesOf(range));
        else
            context.DrawRectangle(PickedFill, PickedEdge, ToRect(_layout!.PlaceOf(press.Page, AreaOf(press))));
    }

    private void Fill(DrawingContext context, IBrush brush, int page, IEnumerable<PageRect> parts)
    {
        foreach (var part in parts)
            context.FillRectangle(brush, ToRect(_layout!.PlaceOf(page, part)));
    }

    private static Rect ToRect(PageRect place) => new(place.Left, place.Top, place.Width, place.Height);

    // Picking with the mouse: a click takes the paragraph, a drag from text
    // takes text, and a drag from anywhere else, or with Shift, draws a box. A
    // click on a link follows it, and a drag over one still takes its words.

    private int? PageUnder(Point at)
    {
        if (_layout is null || _document is null)
            return null;

        var page = _layout.PageAt(at.Y);
        return ToRect(_layout.PlaceOf(page)).Contains(at) ? page : null;
    }

    private PageLink? LinkUnder(int page, PagePoint point) =>
        _links.GetValueOrDefault(page, []).FirstOrDefault(link => link.Area.Contains(point));

    private int? LetterUnder(int page, PagePoint point) =>
        _texts.TryGetValue(page, out var text) ? text.LetterAt(point) : null;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var at = e.GetPosition(this);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || PageUnder(at) is not { } page)
            return;

        var point = _layout!.PointOn(page, at.X, at.Y);
        var letter = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? null : LetterUnder(page, point);
        _press = new Press(page, point, at, letter) { To = point };
        e.Pointer.Capture(this);
        e.Handled = true;
        Focus();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var at = e.GetPosition(this);
        if (_press is null)
        {
            ShowWhatIsUnder(at, isBox: e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            return;
        }

        _press.HasMoved |= Math.Abs(at.X - _press.At.X) > Slip || Math.Abs(at.Y - _press.At.Y) > Slip;
        _press.To = _layout!.PointOn(_press.Page, at.X, at.Y);
        InvalidateVisual();
    }

    // Where a link goes is said before it is clicked.
    private void ShowWhatIsUnder(Point at, bool isBox)
    {
        var page = PageUnder(at);
        var point = page is null ? default : _layout!.PointOn(page.Value, at.X, at.Y);
        var link = page is null || isBox ? null : LinkUnder(page.Value, point);

        Cursor = page is null ? null
            : link is not null ? OverLink
            : !isBox && LetterUnder(page.Value, point) is not null ? OverText
            : OverPaper;
        ToolTip.SetTip(this, link switch
        {
            { To: { } to } => $"Go to page {to.Page}",
            { Address: { } address } => address.ToString(),
            _ => null,
        });
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_press is not { } press)
            return;

        // Let go of first: what follows may put the focus elsewhere.
        _press = null;
        e.Pointer.Capture(null);
        e.Handled = true;
        InvalidateVisual();

        if (!press.HasMoved)
        {
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift) && LinkUnder(press.Page, press.From) is { } link)
                LinkFollowed?.Invoke(link);
            else if (press.Letter is { } letter)
                ParagraphPicked?.Invoke(press.Page, _texts[press.Page], letter);
            else if (_texts.TryGetValue(press.Page, out var text))
                ClickedBesideText?.Invoke(text);
        }
        else if (RangeOf(press) is { } range)
        {
            TextPicked?.Invoke(press.Page, _texts[press.Page], range);
        }
        else
        {
            AreaPicked?.Invoke(press.Page, AreaOf(press));
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _press = null;
        InvalidateVisual();
    }

    private TextRange? RangeOf(Press press) =>
        press.Letter is { } from && _texts[press.Page].NearestLetter(press.To) is { } to
            ? TextRange.Between(from, to)
            : null;

    private PageRect AreaOf(Press press) =>
        PageRect.Between(press.From, press.To).Within(_document!.Pages[press.Page - 1]);
}
