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
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.Views;

/// <summary>
/// An entry's tags and the way to change them, the same on the page and in
/// review.
/// </summary>
public partial class TagLine : UserControl
{
    public static readonly StyledProperty<IEnumerable<Tag>?> TagsProperty =
        AvaloniaProperty.Register<TagLine, IEnumerable<Tag>?>(nameof(Tags));

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<TagLine, ICommand?>(nameof(Command));

    public static readonly StyledProperty<ICommand?> TagCommandProperty =
        AvaloniaProperty.Register<TagLine, ICommand?>(nameof(TagCommand));

    public static readonly StyledProperty<ICommand?> SourceCommandProperty =
        AvaloniaProperty.Register<TagLine, ICommand?>(nameof(SourceCommand));

    public static readonly StyledProperty<bool> CanAddSourceProperty =
        AvaloniaProperty.Register<TagLine, bool>(nameof(CanAddSource));

    public TagLine()
    {
        InitializeComponent();
    }

    public IEnumerable<Tag>? Tags
    {
        get => GetValue(TagsProperty);
        set => SetValue(TagsProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>What a click on a tag does with it, or null for nothing.</summary>
    public ICommand? TagCommand
    {
        get => GetValue(TagCommandProperty);
        set => SetValue(TagCommandProperty, value);
    }

    /// <summary>Gives the entry a source, offered here beside the tags.</summary>
    public ICommand? SourceCommand
    {
        get => GetValue(SourceCommandProperty);
        set => SetValue(SourceCommandProperty, value);
    }

    public bool CanAddSource
    {
        get => GetValue(CanAddSourceProperty);
        set => SetValue(CanAddSourceProperty, value);
    }
}
