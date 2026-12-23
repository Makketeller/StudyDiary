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
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Views;

/// <summary>
/// An entry's title or body, drawn. <see cref="MarkdownReader"/> says what each part
/// is; this makes a control for it and gives it a class, and Look.axaml says
/// how that class looks.
/// </summary>
public sealed class EntryText : Decorator
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<EntryText, string?>(nameof(Text));

    public static readonly StyledProperty<IAttachments?> AttachmentsProperty =
        AvaloniaProperty.Register<EntryText, IAttachments?>(nameof(Attachments));

    public static readonly StyledProperty<string> LookProperty =
        AvaloniaProperty.Register<EntryText, string>(nameof(Look), Body);

    private const string Body = "reading";

    /// <summary>The class its running text has: "reading", "title" or "question".</summary>
    public string Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Where the images in the text are.</summary>
    public IAttachments? Attachments
    {
        get => GetValue(AttachmentsProperty);
        set => SetValue(AttachmentsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty || change.Property == LookProperty || change.Property == AttachmentsProperty)
            Child = Column(MarkdownReader.Read(Text ?? ""));
    }

    private StackPanel Column(ImmutableArray<TextBlockPart> parts)
    {
        var column = new StackPanel { Classes = { "parts" } };
        column.Children.AddRange(parts.Select(ControlFor));
        return column;
    }

    private Control ControlFor(TextBlockPart part) => part switch
    {
        ProsePart prose => Words(prose.Pieces, Look),
        // Nothing in a title is larger or smaller than the title.
        HeadingPart heading when Look != Body => Words(heading.Pieces, Look),
        HeadingPart heading => Words(heading.Pieces, $"heading{Math.Min(heading.Level, 3)}"),
        ListPart list => List(list),
        QuotePart quote => new Border { Classes = { "quote" }, Child = Column(quote.Parts) },
        CodePart code => Code(code),
        // Drawn again as soon as it is known where the images are.
        ImagePart image => Attachments is null ? new Panel() : new AttachedImage(image, Attachments),
        RulePart => new Border { Classes = { "rule" } },
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "No control draws this part."),
    };

    private static LinkedText Words(ImmutableArray<TextPiece> pieces, string look)
    {
        var words = new LinkedText { Classes = { look } };
        words.Show(pieces);
        return words;
    }

    // Two columns, so that a long item's second line starts under its first.
    private Grid List(ListPart list)
    {
        var grid = new Grid { Classes = { "list" }, ColumnDefinitions = new("Auto,*") };

        for (var row = 0; row < list.Items.Length; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            var mark = new TextBlock { Classes = { Look, "mark" }, Text = list.Items[row].Mark };
            Grid.SetRow(mark, row);

            var item = Column(list.Items[row].Parts);
            Grid.SetRow(item, row);
            Grid.SetColumn(item, 1);

            grid.Children.AddRange([mark, item]);
        }

        return grid;
    }

    // Code keeps its lines: a long one is scrolled to, never folded.
    private static Border Code(CodePart code) => new()
    {
        Classes = { "code" },
        Child = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new SelectableTextBlock { Classes = { "code" }, Text = code.Code },
        },
    };
}
