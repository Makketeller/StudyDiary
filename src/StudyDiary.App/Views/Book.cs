// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;
using Path = Avalonia.Controls.Shapes.Path;

namespace StudyDiary.App.Views;

/// <summary>
/// The open book: two pages of the daily log, and the leaf between them while
/// one is turned (DESIGN §8). It lays a month out when it is first opened at
/// one, always at the same size: the view around it makes the whole book fit
/// the window. Which day stands on which page is <see cref="BookPages"/>'s.
/// </summary>
public sealed class Book : Panel
{
    private const double LeafWidth = 472;
    private const double LeafHeight = 560;
    private const double Edge = 12;

    // The part of a leaf that is written on, over the name of the month at its foot.
    private const double Aside = 42;
    private const double Above = 34;
    private const double TextWidth = LeafWidth - 2 * Aside;
    private const double TextHeight = 470;

    private const double MonthHeight = 54;
    private const double NameHeight = 24;
    private const double LearnedHeight = 30;
    private const double BetweenDays = 28;
    private const double UnderTheName = 8;
    private const double BetweenPosts = 18;
    private const double HighestImage = 300;
    private const double MissingImage = 100;

    // Looking at the leaf from this far away, in the same measure as its width.
    private const double Distance = 2400;
    private static readonly TimeSpan TurnTime = TimeSpan.FromMilliseconds(700);

    // The mouse wheel turns one page for each time it is moved, however far.
    private static readonly TimeSpan WheelPause = TimeSpan.FromMilliseconds(180);

    public const double WholeWidth = 2 * LeafWidth + 2 * Edge;
    public const double LargestScale = 1.5;

    private readonly Border _cover = new() { Classes = { "cover" } };
    private readonly Panel _trial = new() { Classes = { "leafText" }, Width = TextWidth, IsVisible = false };
    private readonly Dictionary<int, ImmutableArray<ImmutableArray<BookPiece>>> _pages = [];
    private readonly Dictionary<string, double> _imageHeights = [];

    private LogReadingViewModel? _reading;
    private Spread? _open;
    private Leaf? _left;
    private Leaf? _right;
    private Turn? _turn;
    private bool _awaitsFrame;
    private bool _isTelling;
    private int _asked;
    private ulong _wheeled;

    private readonly record struct PageAt(int Month, int Page);

    // Without a left page it is open at the first one, which can be on the right.
    private sealed record Spread(PageAt? Left, PageAt? Right, bool HasEarlier, bool HasLater);

    private sealed class Turn(Leaf up, Leaf down, Leaf[] gone, bool isForward)
    {
        /// <summary>The page that is lifted, and then the one on its back.</summary>
        public Leaf Up { get; } = up;
        public Leaf Down { get; } = down;
        public Leaf[] Gone { get; } = gone;
        public bool IsForward { get; } = isForward;
        public TimeSpan? Begun { get; set; }
    }

    private sealed class Leaf : Panel
    {
        public Leaf(bool isRight)
        {
            Width = LeafWidth;
            Height = LeafHeight;
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Top;
            Margin = new Thickness(isRight ? Edge + LeafWidth : Edge, Edge, 0, 0);
            // It turns about the middle of the book.
            RenderTransformOrigin = new RelativePoint(isRight ? 0 : 1, 0.5, RelativeUnit.Relative);
            Classes.AddRange(["leaf", isRight ? "right" : "left"]);
            Children.AddRange([new Border { Classes = { "paper" } }, new Border { Classes = { "fold" } }, Shade]);
        }

        /// <summary>Darkens the leaf while it stands on its edge.</summary>
        public Border Shade { get; } = new() { Classes = { "shade" }, Opacity = 0, IsHitTestVisible = false, ZIndex = 1 };
    }

    public Book()
    {
        Width = WholeWidth;
        Height = LeafHeight + 2 * Edge;
        Focusable = true;
        FocusAdorner = null;
        AutomationProperties.SetName(this, "Your log as a book");
        Children.AddRange([_cover, _trial]);
        ActualThemeVariantChanged += (_, _) => Paint();
    }

    /// <summary>The book has been opened at other pages.</summary>
    public event Action? Opened;

    public bool HasEarlier => _open is { HasEarlier: true };

    public bool HasLater => _open is { HasLater: true };

    /// <summary>Whether pages turn at once, for someone who asked for less motion.</summary>
    public bool IsStill { get; set; }

    public void Read(LogReadingViewModel? reading)
    {
        if (_reading is not null)
            _reading.PropertyChanged -= OnReadingChanged;

        _reading = reading;
        if (reading is not null)
            reading.PropertyChanged += OnReadingChanged;
        Refill();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Paint();
        if (_open is null)
            Refill();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _awaitsFrame = false;
        Arrive();
    }

    private void OnReadingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LogReadingViewModel.Months))
            Refill();
        else if (e.PropertyName is nameof(LogReadingViewModel.Place) && !_isTelling && _reading is { } reading && !IsInSight(reading.Place))
            OpenAt(reading.Place);
    }

    private void Refill()
    {
        _pages.Clear();
        _open = null;
        if (_reading is { } reading && this.IsAttachedToVisualTree())
            OpenAt(reading.Place);
        else
            Lay(null);
    }

    // The covers are the theme's own colour, which in a dark theme is a light
    // one and would outshine the pages.
    private void Paint() =>
        _cover.Opacity = ThemeColours.ThemeOf(ActualThemeVariant).IsDark ? 0.5 : 1;

    // Which pages

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void OpenAt(int place)
    {
        if (_reading is not { } reading)
            return;

        var asked = ++_asked;
        var (month, day) = MonthOf(reading, place);
        var pages = await PagesOf(reading, month);
        if (asked != _asked)
            return;

        // A month begins on the left where one can choose.
        var page = pages.TakeWhile(page => !page.Any(piece => piece.Day == day && Begins(piece))).Count();
        var spread = OpenWith(new PageAt(month, page - page % 2), null);
        Lay(spread);
        Tell();
    }

    public async void TurnOver()
    {
        Arrive();
        if (_reading is not { } reading || _open is not { HasLater: true, Right: { } right })
            return;

        var asked = ++_asked;
        var next = Next(right)!.Value;
        await PagesOf(reading, next.Month);
        // The page on its other side can begin the month after.
        if (Next(next) is { } other)
            await PagesOf(reading, other.Month);
        if (asked == _asked)
            Lift(OpenWith(next, null), isForward: true);
    }

    public async void TurnBack()
    {
        Arrive();
        if (_reading is not { } reading || _open is not { HasEarlier: true, Left: { } left })
            return;

        var asked = ++_asked;
        var right = await BeforeAsync(reading, left);
        var other = right is { } known ? await BeforeAsync(reading, known) : null;
        if (asked == _asked && right is not null)
            Lift(OpenWith(other, right), isForward: false);
    }

    private Spread OpenWith(PageAt? left, PageAt? right)
    {
        right ??= left is { } page ? Next(page) : null;
        return new Spread(
            left, right,
            HasEarlier: left is { } first && first != default,
            HasLater: right is { } last && Next(last) is not null);
    }

    private PageAt? Next(PageAt page) =>
        page.Page + 1 < _pages[page.Month].Length ? page with { Page = page.Page + 1 }
        : page.Month + 1 < _reading!.Months.Length ? new PageAt(page.Month + 1, 0)
        : null;

    private async Task<PageAt?> BeforeAsync(LogReadingViewModel reading, PageAt page)
    {
        if (page.Page > 0)
            return page with { Page = page.Page - 1 };

        return page.Month == 0 ? null
            : new PageAt(page.Month - 1, (await PagesOf(reading, page.Month - 1)).Length - 1);
    }

    private static (int Month, int Day) MonthOf(LogReadingViewModel reading, int place)
    {
        var month = 0;
        while (place >= reading.Months[month].Days.Length)
            place -= reading.Months[month++].Days.Length;
        return (month, place);
    }

    private int PlaceOf(int month, int day) => _reading!.Months.Take(month).Sum(before => before.Days.Length) + day;

    private static bool Begins(BookPiece piece) => piece is { Block: 0, From: 0 };

    private IEnumerable<BookPiece> PiecesOn(PageAt? page) => page is { } at ? _pages[at.Month][at.Page] : [];

    private bool IsInSight(int place) => _open is { } open
        && new[] { open.Left, open.Right }.Any(page =>
            PiecesOn(page).Any(piece => Begins(piece) && PlaceOf(page!.Value.Month, piece.Day) == place));

    // The slider follows the pages. At the last ones it stands at its end.
    private void Tell()
    {
        if (_reading is not { } reading || _open is not { } open)
            return;

        var pieces = new[] { open.Left, open.Right }
            .SelectMany(page => PiecesOn(page).Select(piece => (page!.Value.Month, Piece: piece))).ToList();
        var first = pieces.Exists(piece => Begins(piece.Piece)) ? pieces.First(piece => Begins(piece.Piece)) : pieces[0];
        _isTelling = true;
        reading.Place = open.HasLater ? PlaceOf(first.Month, first.Piece.Day) : reading.LastPlace;
        _isTelling = false;
        Opened?.Invoke();
    }

    // Laying a month out

    private async Task<ImmutableArray<ImmutableArray<BookPiece>>> PagesOf(LogReadingViewModel reading, int month)
    {
        if (_pages.TryGetValue(month, out var known))
            return known;

        var days = reading.Months[month].Days;
        await FindImageHeightsAsync(reading.Attachments, days);
        var pages = BookPages.Of([.. days.Select(BlocksOf)], TextHeight, MonthHeight);
        // Another thing may have been written meanwhile, and the months be others.
        if (reading.Months.Length > month && reading.Months[month].Days == days)
            _pages[month] = pages;
        return pages;
    }

    // A picture is read after the words around it are on screen, but how high it
    // is decides what else is on the page.
    private async Task FindImageHeightsAsync(IAttachments attachments, ImmutableArray<LogReadingDay> days)
    {
        var names = days.SelectMany(day => day.Posts).SelectMany(post => AttachmentName.In(post.Body))
            .Where(name => !_imageHeights.ContainsKey(name)).Distinct().ToList();
        if (names.Count == 0)
            return;

        var heights = await Task.Run(() => names.ConvertAll(name => HeightOf(attachments, name)));
        foreach (var (name, height) in names.Zip(heights))
            _imageHeights[name] = height;
    }

    private static double HeightOf(IAttachments attachments, string name)
    {
        try
        {
            using var file = attachments.Open(name);
            return file is not null && ImageReader.SizeOf(file) is { } size
                ? Math.Min(HighestImage, Math.Min(size.Width, TextWidth) * size.Height / size.Width)
                : MissingImage;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return MissingImage;
        }
    }

    private ImmutableArray<BookBlock> BlocksOf(LogReadingDay day) =>
    [
        new BookBlock(NameHeight, BetweenDays, []),
        .. day.Posts.Select((post, i) => TryOut(post, i == 0 ? UnderTheName : BetweenPosts)),
        .. day.HasEntries ? [new BookBlock(LearnedHeight, 4, [])] : ImmutableArray<BookBlock>.Empty,
    ];

    // Laid out where nobody sees it, to ask how high it is and where its lines end.
    private BookBlock TryOut(LogPostText post, double space)
    {
        var words = Words(post, attachments: null);
        _trial.Children.Add(words);
        words.Measure(new Size(TextWidth, double.PositiveInfinity));
        words.Arrange(new Rect(words.DesiredSize.WithWidth(TextWidth)));
        var block = new BookBlock(Math.Ceiling(words.DesiredSize.Height), space, BreaksIn(words));
        _trial.Children.Clear();
        return block;
    }

    private EntryText Words(LogPostText post, IAttachments? attachments) => new()
    {
        ImageHeights = name => _imageHeights.GetValueOrDefault(name, MissingImage),
        Attachments = attachments,
        Text = post.Body,
        Width = TextWidth,
    };

    // Between two parts, and between two lines of one, but never so that a
    // single line stands alone.
    private static ImmutableArray<double> BreaksIn(EntryText words)
    {
        var breaks = new SortedSet<double>();
        foreach (var control in words.GetVisualDescendants().OfType<Control>())
        {
            if (control.TranslatePoint(default, words) is not { } corner)
                continue;

            if (control.GetVisualParent() is StackPanel parts && parts.Classes.Contains("parts") && corner.Y > 0)
                breaks.Add(corner.Y);

            if (control is not TextBlock { TextLayout.TextLines: { Count: > 3 } lines } text)
                continue;

            var share = text.Bounds.Height / lines.Sum(line => line.Height);
            var y = corner.Y;
            for (var line = 0; line < lines.Count - 2; line++)
            {
                y += lines[line].Height * share;
                if (line > 0)
                    breaks.Add(y);
            }
        }

        return [.. breaks];
    }

    // What stands on a page

    private Leaf LeafFor(PageAt? page, bool isRight, bool isLast)
    {
        var leaf = new Leaf(isRight);
        if (page is { } at)
        {
            var month = _reading!.Months[at.Month];
            var text = new StackPanel { Classes = { "leafText" }, Width = TextWidth, Margin = new Thickness(Aside, Above, Aside, 0) };
            if (at.Page == 0)
                text.Children.Add(new TextBlock { Classes = { "month" }, Text = month.Name, Height = MonthHeight });

            var isFirst = true;
            foreach (var piece in _pages[at.Month][at.Page])
            {
                text.Children.Add(Drawn(month.Days[piece.Day], piece, isFirst));
                isFirst = false;
            }

            leaf.Children.Add(text);
            if (at.Page > 0 && !isLast)
                leaf.Children.Add(Foot(month.Name));
        }

        if (isLast)
            leaf.Children.Add(Foot("The newest page. The next one is yours to write."));
        return leaf;
    }

    private static TextBlock Foot(string text) => new() { Classes = { "muted", "foot" }, Text = text };

    private Control Drawn(LogReadingDay day, BookPiece piece, bool isFirst)
    {
        var isWhole = piece.From == 0;
        if (piece.Block == 0)
            return NameOf(day, isFirst);

        if (piece.Block > day.Posts.Length)
        {
            var learned = new Button
            {
                Classes = { "quiet", "learned" },
                Height = LearnedHeight,
                Margin = new Thickness(-8, isFirst ? 0 : 4, 0, 0),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Children = { new Path { Classes = { "icon", "diary" } }, new TextBlock { Text = day.LearnedText } },
                },
            };
            learned.Click += (_, _) => _reading?.ShowSlip(day);
            return learned;
        }

        var post = day.Posts[piece.Block - 1];
        var words = Words(post, _reading!.Attachments);
        ToolTip.SetTip(words, $"Written at {post.Time}");
        Canvas.SetTop(words, -piece.From);
        return new Canvas
        {
            Width = TextWidth,
            Height = piece.To - piece.From,
            Margin = new Thickness(0, isFirst || !isWhole ? 0 : piece.Block == 1 ? UnderTheName : BetweenPosts, 0, 0),
            ClipToBounds = true,
            Children = { words },
        };
    }

    private static Panel NameOf(LogReadingDay day, bool isFirst)
    {
        var name = new Button { Classes = { "bookDay" }, Content = day.Heading, Height = NameHeight };
        name.Click += (_, _) => day.Open();
        ToolTip.SetTip(name, "Open this day in the log");
        var line = new Panel { Margin = new Thickness(0, isFirst ? 0 : BetweenDays, 0, 0), Children = { name } };
        if (day.HasBookmark)
        {
            var bookmark = new Path { Classes = { "bookmark" } };
            ToolTip.SetTip(bookmark, "You opened the book here");
            line.Children.Add(bookmark);
        }

        return line;
    }

    // Opening and turning

    private void Lay(Spread? spread)
    {
        Arrive();
        foreach (var leaf in new[] { _left, _right }.OfType<Leaf>())
            Children.Remove(leaf);

        _open = spread;
        (_left, _right) = LeavesFor(spread);
        Children.AddRange(new[] { _left, _right }.OfType<Leaf>());
    }

    private (Leaf? Left, Leaf? Right) LeavesFor(Spread? spread) => spread is null
        ? (null, null)
        : (LeafFor(spread.Left, isRight: false, isLast: false), LeafFor(spread.Right, isRight: true, isLast: !spread.HasLater));

    private void Lift(Spread spread, bool isForward)
    {
        if (IsStill || TopLevel.GetTopLevel(this) is null || _left is not { } oldLeft || _right is not { } oldRight)
        {
            Lay(spread);
            Tell();
            return;
        }

        var hadTheKeyboard = IsKeyboardFocusWithin && !IsFocused;
        _open = spread;
        (_left, _right) = LeavesFor(spread);
        _turn = isForward
            ? new Turn(oldRight, _left!, [oldLeft, oldRight], isForward)
            : new Turn(oldLeft, _right!, [oldLeft, oldRight], isForward);
        // The new pages lie under the old ones, except the one on the back of
        // the leaf.
        Children.InsertRange(1, [_left!, _right!]);
        _turn.Up.ZIndex = _turn.Down.ZIndex = 1;
        Hold(0);
        // What had it goes with its page.
        if (hadTheKeyboard)
            Focus();
        Tell();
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
        if (_turn is not { } turn)
            return;

        turn.Begun ??= time;
        var part = (time - turn.Begun.Value) / TurnTime;
        if (part >= 1)
        {
            Arrive();
            return;
        }

        // Slowly from the table and slowly down again.
        Hold((1 - Math.Cos(part * Math.PI)) / 2);
        AwaitFrame();
    }

    // The leaf on its way over, from 0 to 1.
    private void Hold(double part)
    {
        var turn = _turn!;
        var (shown, hidden) = part < 0.5 ? (turn.Up, turn.Down) : (turn.Down, turn.Up);
        var angle = part < 0.5 ? 180 * part : 180 * (part - 1);
        shown.IsVisible = true;
        hidden.IsVisible = false;
        shown.RenderTransform = new Rotate3DTransform(0, turn.IsForward ? -angle : angle, 0, 0, 0, 0, Distance);
        shown.Shade.Opacity = Math.Sin(part * Math.PI) * 0.22;
    }

    private void Arrive()
    {
        if (_turn is not { } turn)
            return;

        _turn = null;
        foreach (var leaf in turn.Gone)
            Children.Remove(leaf);
        turn.Down.RenderTransform = null;
        turn.Down.Shade.Opacity = 0;
        turn.Down.IsVisible = true;
        turn.Down.ZIndex = 0;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.Handled)
            Focus();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var isStillMoving = e.Timestamp - _wheeled < WheelPause.TotalMilliseconds;
        _wheeled = e.Timestamp;
        e.Handled = true;
        // With Ctrl it makes text larger everywhere else, and no one means a page by it.
        if (isStillMoving || _turn is not null || e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;

        if (e.Delta.Y < 0)
            TurnOver();
        else if (e.Delta.Y > 0)
            TurnBack();
    }
}
