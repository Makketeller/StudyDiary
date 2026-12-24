// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// Where an entry came from, the same on the page and in review. What a click
/// opens is up to the page it is on.
/// </summary>
public partial class SourceLine : UserControl
{
    public static readonly StyledProperty<SourceNote?> SourceProperty =
        AvaloniaProperty.Register<SourceLine, SourceNote?>(nameof(Source));

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<SourceLine, ICommand?>(nameof(Command));

    public static readonly StyledProperty<bool> NeedsPdfProperty =
        AvaloniaProperty.Register<SourceLine, bool>(nameof(NeedsPdf));

    public static readonly DirectProperty<SourceLine, bool> CanOpenProperty =
        AvaloniaProperty.RegisterDirect<SourceLine, bool>(nameof(CanOpen), line => line.CanOpen);

    private bool _canOpen;

    public SourceLine()
    {
        InitializeComponent();
    }

    public SourceNote? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>True where a click opens the PDF and not the paper's page.</summary>
    public bool NeedsPdf
    {
        get => GetValue(NeedsPdfProperty);
        set => SetValue(NeedsPdfProperty, value);
    }

    public bool CanOpen
    {
        get => _canOpen;
        private set => SetAndRaise(CanOpenProperty, ref _canOpen, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty || change.Property == NeedsPdfProperty)
            CanOpen = NeedsPdf ? Source is { HasPdf: true } : Source is { Paper: not null };
    }
}
