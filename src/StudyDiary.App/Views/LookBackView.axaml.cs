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
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// "Look back": memory lane with the card over it. This says how large
/// everything is in the window at hand, and paints it for the theme and the
/// time of day.
/// </summary>
public partial class LookBackView : UserControl
{
    // The page as it was drawn, at the size where everything is as large as it says.
    private static readonly Size Drawn = new(984, 700);
    private const double SmallestScale = 0.72;
    private const double LargestScale = 1.25;

    // The sun stands beside the card, smaller where there is less room.
    private const double RoomForTheSun = 126;
    private const double LeastRoomForTheSun = 56;
    private const double CardWithASmallerSun = 560;
    private const double WidestCard = 740;
    private const double HighestCard = 460;
    private const double PartForThePicture = 0.42;

    // In a narrower page the flowers would stand on the next day's date, and
    // even the button alone needs the lane to be a little higher.
    private const double NarrowestWithFlowers = 800;
    private const double RoomForTheButton = 26;

    // And in this one the heading needs the room of what the button at the top says.
    private const double NarrowestWithWords = 660;

    // Over the bottom of the page: the lane, with Puff on it.
    private const double UnderTheCard = 282;

    private readonly DispatcherTimer _minute = new() { Interval = TimeSpan.FromMinutes(1) };

    private LookBackViewModel? _lookBack;

    public LookBackView()
    {
        InitializeComponent();
        ArrowReading.AddTo(Page, beside: () => _lookBack is { CanGoBackToTheDay: true } ? BackButton : Lane.StoneOfTheDay);
        // Or the arrow keys would stop on a text that needs no scrolling.
        Page.ScrollChanged += (_, _) => Page.Focusable = Page.Extent.Height > Page.Viewport.Height;
        DiaryKeys.Tell(AnotherButton, "Another day", DiaryKeys.AnotherDay);
        ToolTip.SetTip(StillButton, "Something you wrote long ago and still knew");

        Lane.Pressed += day => _lookBack?.GoTo(day);
        Lane.Stepped += Step;
        ActualThemeVariantChanged += (_, _) => Paint();
        _minute.Tick += (_, _) => _lookBack?.NoticeTheTime();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _minute.Start();
        Paint();
        AskAboutMotion();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _minute.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    // An entry point, so it may be async void (ARCHITECTURE).
    private async void AskAboutMotion() => Lane.IsStill = await SystemMotion.IsReducedAsync();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_lookBack is not null)
            _lookBack.PropertyChanged -= OnLookBackChanged;

        _lookBack = DataContext as LookBackViewModel;
        if (_lookBack is not null)
        {
            _lookBack.PropertyChanged += OnLookBackChanged;
            Lane.Show(_lookBack.Stones, isWay: false);
        }

        Paint();
    }

    private void OnLookBackChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            // Another day is read from its top.
            case nameof(LookBackViewModel.Date):
            case nameof(LookBackViewModel.Remembered):
                Page.Offset = default;
                break;

            // What was pressed may be gone, and the keyboard with it.
            case nameof(LookBackViewModel.Card):
                Page.Offset = default;
                if (Middle.IsKeyboardFocusWithin || StillButton.IsFocused)
                    FocusOnce.Shown(() => ArrowReading.StartOn(Page), NavigationMethod.Tab);
                break;

            case nameof(LookBackViewModel.Stones) when _lookBack is not null:
                Lane.Show(_lookBack.Stones, _lookBack.WasGoneTo);
                break;

            case nameof(LookBackViewModel.Sky):
                Paint();
                break;
        }
    }

    // The arrow keys choose a day as they choose a row in a list. At the end
    // of the lane they are left for the page, and lead to the menu.
    private void Step(KeyEventArgs e)
    {
        if (_lookBack is not { } lookBack)
            return;

        if (e.Key == Key.Left && lookBack.Earlier is not null)
            lookBack.ShowEarlier();
        else if (e.Key == Key.Right && lookBack.Later is not null)
            lookBack.ShowLater();
        else if (e.Key == Key.Up)
            OverTheLane().Focus(NavigationMethod.Directional);
        else
            return;

        e.Handled = true;
    }

    // The nearest thing to press, or to scroll.
    private InputElement OverTheLane()
    {
        if (LearnedButton.IsEffectivelyVisible)
            return LearnedButton;
        if (BackButton.IsEffectivelyVisible)
            return BackButton;

        return ArrowReading.StartOn(Page) is var start && start != Lane.StoneOfTheDay ? start : AnotherButton;
    }

    // Esc goes back to the day first, and then to the list as on every page.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is not { Handled: false, Key: Key.Escape, KeyModifiers: KeyModifiers.None } || _lookBack is not { CanGoBackToTheDay: true })
            return;

        _lookBack.BackToTheDay();
        e.Handled = true;
    }

    // Before anything on the page is asked how large it is, so that it takes one layout.
    protected override Size MeasureOverride(Size availableSize)
    {
        if (double.IsFinite(availableSize.Width) && double.IsFinite(availableSize.Height))
            FitInto(availableSize);
        return base.MeasureOverride(availableSize);
    }

    private void FitInto(Size page)
    {
        var scale = Math.Clamp(Math.Min(page.Width / Drawn.Width, page.Height / Drawn.Height), SmallestScale, LargestScale);
        var room = Math.Clamp((page.Width - CardWithASmallerSun) / 2, LeastRoomForTheSun, RoomForTheSun);
        var card = Math.Min(page.Width - 2 * room, WidestCard);
        var isNarrow = page.Width < NarrowestWithFlowers;
        Card.Width = card;
        Card.MaxHeight = HighestCard;
        Picture.Width = card * PartForThePicture;
        Lane.Scale = scale;
        Lane.Lift = isNarrow ? RoomForTheButton : 0;
        Middle.Margin = new Thickness(0, 0, 0, UnderTheCard * scale + Lane.Lift);
        Flowers.IsVisible = !isNarrow;
        AnotherWords.IsVisible = page.Width >= NarrowestWithWords;
        Sky.Scale = Math.Min(scale, room / RoomForTheSun);
        Sky.Side = (page.Width - card) / 2;
    }

    private void Paint()
    {
        if (_lookBack is null || !this.IsAttachedToVisualTree())
            return;

        var colours = SkyColours.Of(ThemeColours.ThemeOf(ActualThemeVariant), _lookBack.Sky);
        Sky.Colours = colours;
        Lane.Paint(colours);
        DateText.Foreground = RememberedText.Foreground = new SolidColorBrush(Color.Parse(colours.Date));
    }
}
