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
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>The diary, and the guides' box and ring over it (DESIGN §10).</summary>
public partial class GuidedDiaryView : UserControl
{
    // Where the box stands: clear of what is at the bottom right already.
    private const double Edge = 24;
    private const double OverButtons = 100;
    private const double UnderUndo = 88;
    private const double WritingSheetWidth = 1240;
    private const double GraphSheetWidth = 1040;
    private const double Menu = 208;
    private const double SidePanelOfWriting = 260;
    private const double SidePanelOfReader = 360;

    private readonly DispatcherTimer _calling = new() { Interval = TimeSpan.FromMilliseconds(450) };

    private Window? _window;
    private DiaryViewModel? _diary;

    public GuidedDiaryView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => PlaceTheBox();
        // Later, because showing a button changes the layout that this is found in.
        Veil.Lost += isLost => Dispatcher.UIThread.Post(() => Box.OffersAWayOn = isLost);
        Veil.Taken += () => _diary?.Guide.Next();
        Veil.Refused += () => CallAttention(true);
        _calling.Tick += (_, _) => CallAttention(false);
    }

    // On the window, which gets a key also when no control has the keyboard.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is null)
            return;

        // On the way down, before anything else hears of the key.
        _window.AddHandler(KeyDownEvent, HoldBack, RoutingStrategies.Tunnel);
        // A button is pressed with Space when the key comes up.
        _window.AddHandler(KeyUpEvent, HoldBack, RoutingStrategies.Tunnel);
        _window.AddHandler(TextInputEvent, HoldBack, RoutingStrategies.Tunnel);
        _window.KeyDown += OnWindowKeyDown;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
        {
            _window.RemoveHandler(KeyDownEvent, HoldBack);
            _window.RemoveHandler(KeyUpEvent, HoldBack);
            _window.RemoveHandler(TextInputEvent, HoldBack);
            _window.KeyDown -= OnWindowKeyDown;
        }

        CallAttention(false);
        Follow(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow(DataContext as DiaryViewModel);
    }

    private void Follow(DiaryViewModel? diary)
    {
        if (_diary is not null)
            _diary.Guide.PropertyChanged -= OnGuideChanged;

        _diary = diary;
        if (diary is null)
            return;

        diary.Guide.PropertyChanged += OnGuideChanged;
        KeepOnePuff();
        PlaceTheBox();
    }

    // The keyboard is held as the mouse is: a shortcut would lead away as well as
    // a click does.
    private void HoldBack(object? sender, KeyEventArgs e)
    {
        if (Veil.IsDown && PlaceOf(e.Source) is { } place
            && !GuideKeys.GoThrough(e.Key, e.PhysicalKey, e.KeyModifiers, place, Veil.Line?.InUse ?? []))
            e.Handled = true;
    }

    private void HoldBack(object? sender, TextInputEventArgs e)
    {
        if (Veil.IsDown && PlaceOf(e.Source) is KeyboardPlace.Held)
            e.Handled = true;
    }

    // Null for what lies over the whole window, such as an open menu.
    private KeyboardPlace? PlaceOf(object? source) => source switch
    {
        Window => KeyboardPlace.Held,
        Visual visual when Box.IsVisualAncestorOf(visual) => KeyboardPlace.Button,
        Visual visual when this.IsVisualAncestorOf(visual) =>
            !Veil.LetsUse(visual) ? KeyboardPlace.Held
            : visual.FindAncestorOfType<TextBox>(includeSelf: true) is null ? KeyboardPlace.Button
            : KeyboardPlace.Text,
        _ => null,
    };

    // A click that does nothing looks broken, so it shows where to click instead.
    private void CallAttention(bool isOn)
    {
        Ring.IsCalled = isOn;
        Box.IsCalled = isOn;
        _calling.Stop();
        if (isOn)
            _calling.Start();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is not { Handled: false, Key: Key.F1, KeyModifiers: KeyModifiers.None } || _diary is not { } diary)
            return;

        if (diary.Guide.IsShown)
            Box.TakeFocus();
        else if (diary.IsBrowsing)
            diary.OpenHelp();
        e.Handled = true;
    }

    // The guide looks at the diary whenever it changes, so this follows it too.
    private void OnGuideChanged(object? sender, PropertyChangedEventArgs e)
    {
        KeepOnePuff();
        PlaceTheBox();
    }

    // While Puff stands on the box it is nowhere else. What is set here comes
    // before the app's own setting, for everything in the diary.
    private void KeepOnePuff()
    {
        if (_diary is { Guide.HasPuff: true })
            Diary.Resources[ThemeKeeper.ShowsPuffResource] = false;
        else
            Diary.Resources.Remove(ThemeKeeper.ShowsPuffResource);
    }

    private void PlaceTheBox()
    {
        if (_diary is not { } diary)
            return;

        var hasSidePanel = diary.Writing is { IsCoveredBySheet: false } writing
            && (writing.Symbols.IsOpen || writing.Constants.IsOpen);
        var right = diary.Reader is not null ? SidePanelOfReader + Edge
            : hasSidePanel ? Math.Max(Edge, (Bounds.Width - WritingSheetWidth) / 2) + SidePanelOfWriting + Edge
            : 2 * Edge;

        // Where the buttons are in the middle, a small window has no room below them.
        double? fromTheTop = diary.Session is { IsSessionOver: true } ? UnderUndo
            : diary.PaperSheet is not null || diary.PracticeStart is not null ? Edge
            // The box to write in is the last thing on the log's page.
            : diary.DailyLog.Writing is not null || diary.Guide.Line?.Target is GuideTarget.LogWrite ? UnderUndo
            : null;

        // The sheets for a graph and a molecule have their buttons at the right,
        // and little at the left of the same row.
        if (diary.Writing is { Graph: not null } or { Molecule: not null })
        {
            Box.HorizontalAlignment = HorizontalAlignment.Left;
            Box.VerticalAlignment = VerticalAlignment.Bottom;
            Box.Margin = new Thickness(Math.Max(Edge, (Bounds.Width - GraphSheetWidth) / 2) + Edge, 0, 0, Edge);
            return;
        }

        // On memory lane at the days before, clear of Puff and of the buttons.
        if (diary is { IsBrowsing: true, ShowsLookBack: true })
        {
            Box.HorizontalAlignment = HorizontalAlignment.Left;
            Box.VerticalAlignment = VerticalAlignment.Bottom;
            Box.Margin = new Thickness(Menu + Edge, 0, 0, Edge);
            return;
        }

        Box.HorizontalAlignment = HorizontalAlignment.Right;
        Box.VerticalAlignment = fromTheTop is null ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        Box.Margin = fromTheTop is { } top
            ? new Thickness(0, top, right, 0)
            : new Thickness(0, 0, right, diary.IsBrowsing ? Edge : OverButtons);
    }
}
