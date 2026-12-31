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
using Avalonia.Layout;
using Avalonia.LogicalTree;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Views;

/// <summary>
/// An entry's title or body, or a log post, drawn. <see cref="MarkdownReader"/> says what each part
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

    public static readonly StyledProperty<bool> AreCoveredProperty =
        AvaloniaProperty.Register<EntryText, bool>(nameof(AreCovered));

    private const string Body = "reading";

    /// <summary>The class its running text has: "reading", "title" or "question".</summary>
    public string Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    private StackPanel _column;
    private ImmutableArray<TextBlockPart> _parts = [];
    private List<AttachedImage> _imagesTakenOff = [];

    public EntryText() => Child = _column = Column([]);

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

    /// <summary>Whether the hidden parts of figures are covered, as in review.</summary>
    public bool AreCovered
    {
        get => GetValue(AreCoveredProperty);
        set => SetValue(AreCoveredProperty, value);
    }

    /// <summary>
    /// How high each image is, by the name of its file, where that has to be known
    /// before it is read. Set before the text.
    /// </summary>
    internal Func<string, double>? ImageHeights { get; set; }

    /// <summary>What the button on each image does, or null for none (<see cref="AttachedImage"/>).</summary>
    internal Action<ImagePart>? HideParts { get; set; }

    /// <summary>Whether that button is only on images that have hidden parts already.</summary>
    internal bool OnlyChangesHiddenParts { get; set; }

    /// <summary>What the button on each molecule does, or null for none.</summary>
    internal Action<MoleculePart>? ChangeMolecule { get; set; }

    /// <summary>What the button under each graph does, or null for none.</summary>
    internal Action<GraphPart>? ChangeGraph { get; set; }

    /// <summary>Lifts the first cover still on. False when none is.</summary>
    internal bool LiftNext() => Images.Any(image => image.LiftNext());

    private IEnumerable<AttachedImage> Images => _column.GetLogicalDescendants().OfType<AttachedImage>();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AreCoveredProperty)
        {
            foreach (var image in Images)
                image.AreCovered = AreCovered;
        }

        if (change.Property == LookProperty || change.Property == AttachmentsProperty)
        {
            Child = _column = Column([]);
            _parts = [];
        }

        if (change.Property == TextProperty || change.Property == LookProperty || change.Property == AttachmentsProperty)
            Show(MarkdownReader.Read(Text ?? ""));
    }

    // Parts that stay the same at the beginning and the end keep their
    // controls. Making them all anew at every key would hold up the typing.
    private void Show(ImmutableArray<TextBlockPart> parts)
    {
        var shorter = Math.Min(parts.Length, _parts.Length);
        var before = 0;
        while (before < shorter && parts[before].IsSameAs(_parts[before]))
            before++;
        var after = 0;
        while (after < shorter - before && parts[^(after + 1)].IsSameAs(_parts[^(after + 1)]))
            after++;

        var count = _parts.Length - before - after;
        _imagesTakenOff = [.. _column.Children.Skip(before).Take(count)
            .SelectMany(control => control.GetSelfAndLogicalDescendants()).OfType<AttachedImage>()];
        _column.Children.RemoveRange(before, count);
        _column.Children.InsertRange(before, parts[before..^after].Select(ControlFor));
        _imagesTakenOff = [];
        _parts = parts;
    }

    private StackPanel Column(ImmutableArray<TextBlockPart> parts)
    {
        var column = new StackPanel { Classes = { "parts", Look } };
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
        FormulaPart formula => FormulaOnItsOwn(formula),
        // Drawn again as soon as it is known where the images are.
        ImagePart image => Attachments is null ? new Panel { Height = HeightOf(image) } : Image(image, Attachments),
        MoleculePart molecule => Molecule(molecule),
        GraphPart graph => Graph(graph),
        RulePart => new Border { Classes = { "rule" } },
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "No control draws this part."),
    };

    private static LinkedText Words(ImmutableArray<TextPiece> pieces, string look)
    {
        var words = new LinkedText { Classes = { look } };
        words.Show(pieces);
        return words;
    }

    // An image already on screen is used again, or it would blink at every key
    // while its name or the list around it is written.
    private AttachedImage Image(ImagePart part, IAttachments attachments)
    {
        if (_imagesTakenOff.Find(image => image.Part.Name == part.Name) is not { } shown)
            return new AttachedImage(part, attachments)
            {
                Height = HeightOf(part),
                AreCovered = AreCovered,
                HideParts = HideParts,
                OnlyChangesHiddenParts = OnlyChangesHiddenParts,
            };

        _imagesTakenOff.Remove(shown);
        (shown.Parent as Panel)?.Children.Remove(shown);
        shown.Part = part;
        return shown;
    }

    private double HeightOf(ImagePart image) => ImageHeights?.Invoke(image.Name) ?? double.NaN;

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

    private static Border Code(CodePart code)
    {
        var text = new SelectableTextBlock { Classes = { "code" } };
        foreach (var piece in CodeReader.Read(code.Code, code.Language))
        {
            var run = new Run(piece.Text);
            if (ClassFor(piece.Kind) is { } look)
                run.Classes.Add(look);
            text.Inlines!.Add(run);
        }

        return new Border { Classes = { "code" }, Child = Sideways(text) };
    }

    // One that is wrong is shown as it was typed, and why.
    private static Control FormulaOnItsOwn(FormulaPart part)
    {
        if (Formula.TryDraw(part.Latex, isOnItsOwn: true, out var problem) is { } formula)
            return new Border { Classes = { "formula" }, Child = Sideways(formula) };

        return new StackPanel
        {
            Classes = { "problem" },
            Children =
            {
                Code(new CodePart(part.Typed)),
                new TextBlock { Classes = { "muted", "problem" }, Text = LinkedText.CannotDraw(problem) },
            },
        };
    }

    // One whose code is wrong is shown as its code, and why.
    private Control Molecule(MoleculePart part)
    {
        if (MoleculePicture.TryDraw(part.Code, out var problem) is not { } picture)
            return new StackPanel
            {
                Classes = { "problem" },
                Children =
                {
                    Code(new CodePart(part.Code)),
                    new TextBlock { Classes = { "muted", "problem" }, Text = $"This molecule can't be drawn. {problem}" },
                },
            };

        picture.Classes.Add("molecule");
        if (ChangeMolecule is not { } change)
            return picture;

        var button = new Button { Classes = { "onPicture" }, Content = "Change" };
        button.Click += (_, _) => change(part);
        ToolTip.SetTip(button, "Change this molecule");
        // Beside it, since a molecule has no empty corner to lie on.
        DockPanel.SetDock(button, Dock.Right);
        return new DockPanel { HorizontalAlignment = HorizontalAlignment.Left, Children = { button, picture } };
    }

    private Control Graph(GraphPart part)
    {
        var graph = GraphText.Read(part.Code);
        if (GraphPlot.Of(graph, out var problem) is not { } plot)
            return new StackPanel
            {
                Classes = { "problem" },
                Children =
                {
                    Code(new CodePart(part.Code)),
                    new TextBlock { Classes = { "muted", "problem" }, Text = $"This graph can't be drawn. {problem}" },
                },
            };

        var picture = new GraphPicture
        {
            Classes = { "graph" },
            Plot = plot,
            Across = graph.Across,
            Up = graph.Up,
            ThirdName = graph.Third,
            // From where it is seen at first. Turning it here changes nothing in the entry.
            Turn = graph.Turn,
            Tilt = graph.Tilt,
        };
        if (ChangeGraph is not { } change)
            return picture;

        var button = new Button { Classes = { "onPicture", "under" }, Content = "Change" };
        button.Click += (_, _) => change(part);
        ToolTip.SetTip(button, "Change this graph");
        // Under it, so that the graph has all the width.
        return new StackPanel { Children = { picture, button } };
    }

    // Code and formulas keep their lines: a long one is scrolled to, never
    // folded.
    private static ScrollViewer Sideways(Control content) => new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Content = content,
    };

    private static string? ClassFor(CodeKind kind) => kind switch
    {
        CodeKind.Keyword => "codeKeyword",
        CodeKind.Text => "codeText",
        CodeKind.Number => "codeNumber",
        CodeKind.Comment => "codeComment",
        _ => null,
    };
}
