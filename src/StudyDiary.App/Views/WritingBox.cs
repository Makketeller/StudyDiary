// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>
/// A text box that shows an image, a molecule, a graph or a constant as a small
/// tag with its name, where the text has a line of code (DESIGN §9). The text itself is the same, so copying,
/// undo and the preview know nothing of it.
/// </summary>
public sealed class WritingBox : TextBox
{
    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<WritingBox, double>(nameof(Zoom), 1);

    private ImagesInText _images = ImagesInText.None;
    private ScrollViewer? _scroller;

    static WritingBox()
    {
        // Every way to move the cursor or a selection ends in one of these.
        foreach (var property in new[] { CaretIndexProperty, SelectionStartProperty, SelectionEndProperty })
        {
            var usual = property.GetMetadata(typeof(TextBox)).CoerceValue;
            property.OverrideMetadata<WritingBox>(new StyledPropertyMetadata<int>(coerce: (box, value) =>
                ((WritingBox)box).Outside(usual?.Invoke(box, value) ?? value, box.GetValue(property))));
        }
    }

    /// <summary>1 for the usual size.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>The size of its letters while nothing is made larger or smaller.</summary>
    public double UsualFontSize { get; init; } = 15;

    /// <summary>The height of its lines then.</summary>
    public double UsualLineHeight { get; init; } = 22;

    public override void EndInit()
    {
        Resize();
        base.EndInit();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _scroller = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ZoomProperty)
            KeptPlace.While(_scroller, Resize);
    }

    // The letters themselves and not a picture of them: the box stays as large
    // as it is, and holds more or fewer.
    private void Resize()
    {
        FontSize = UsualFontSize * Zoom;
        LineHeight = UsualLineHeight * Zoom;
    }

    // Styled as any other text box. Look.axaml gives it its own presenter.
    protected override Type StyleKeyOverride => typeof(TextBox);

    private int Outside(int cursor, int from)
    {
        _images = _images.For(Text);
        return ImagePlace.Outside(_images.Places, cursor, from);
    }
}

/// <summary>Lays out the text of a <see cref="WritingBox"/>, with its images as tags.</summary>
public sealed class WritingPresenter : TextPresenter
{
    public static readonly StyledProperty<IBrush?> TagBackgroundProperty =
        AvaloniaProperty.Register<WritingPresenter, IBrush?>(nameof(TagBackground));

    public static readonly StyledProperty<IBrush?> TagBorderProperty =
        AvaloniaProperty.Register<WritingPresenter, IBrush?>(nameof(TagBorder));

    public static readonly StyledProperty<IBrush?> TagForegroundProperty =
        AvaloniaProperty.Register<WritingPresenter, IBrush?>(nameof(TagForeground));

    public static readonly StyledProperty<Geometry?> TagIconProperty =
        AvaloniaProperty.Register<WritingPresenter, Geometry?>(nameof(TagIcon));

    public static readonly StyledProperty<Geometry?> MoleculeIconProperty =
        AvaloniaProperty.Register<WritingPresenter, Geometry?>(nameof(MoleculeIcon));

    public static readonly StyledProperty<Geometry?> GraphIconProperty =
        AvaloniaProperty.Register<WritingPresenter, Geometry?>(nameof(GraphIcon));

    public static readonly StyledProperty<Geometry?> ConstantIconProperty =
        AvaloniaProperty.Register<WritingPresenter, Geometry?>(nameof(ConstantIcon));

    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<WritingPresenter, double>(nameof(Zoom), 1);

    private ImagesInText _images = ImagesInText.None;
    private double _width = double.PositiveInfinity;

    public IBrush? TagBackground
    {
        get => GetValue(TagBackgroundProperty);
        set => SetValue(TagBackgroundProperty, value);
    }

    public IBrush? TagBorder
    {
        get => GetValue(TagBorderProperty);
        set => SetValue(TagBorderProperty, value);
    }

    public IBrush? TagForeground
    {
        get => GetValue(TagForegroundProperty);
        set => SetValue(TagForegroundProperty, value);
    }

    public Geometry? TagIcon
    {
        get => GetValue(TagIconProperty);
        set => SetValue(TagIconProperty, value);
    }

    public Geometry? MoleculeIcon
    {
        get => GetValue(MoleculeIconProperty);
        set => SetValue(MoleculeIconProperty, value);
    }

    public Geometry? GraphIcon
    {
        get => GetValue(GraphIconProperty);
        set => SetValue(GraphIconProperty, value);
    }

    public Geometry? ConstantIcon
    {
        get => GetValue(ConstantIconProperty);
        set => SetValue(ConstantIconProperty, value);
    }

    /// <summary>How large the tags are. 1 for the usual size.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    // The base class keeps the width it lays out for to itself, so it is
    // followed here in the same two steps.
    protected override Size MeasureOverride(Size availableSize)
    {
        _width = availableSize.Width;
        return base.MeasureOverride(availableSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var arranged = base.ArrangeOverride(finalSize);
        if (Math.Abs(_width - finalSize.Width) > 1e-6)
            _width = Math.Ceiling(finalSize.Width);
        return arranged;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TagBackgroundProperty || change.Property == TagBorderProperty
            || change.Property == TagForegroundProperty || change.Property == TagIconProperty
            || change.Property == MoleculeIconProperty || change.Property == GraphIconProperty
            || change.Property == ConstantIconProperty || change.Property == ZoomProperty)
            InvalidateTextLayout();
    }

    protected override TextLayout CreateTextLayout()
    {
        _images = _images.For(Text);
        if (_images.Places.Count == 0)
            return base.CreateTextLayout();

        var usual = Properties(Foreground);
        var width = _width > 0 ? _width : double.PositiveInfinity;
        return new TextLayout(
            new Source(Spans(usual)),
            new GenericTextParagraphProperties(
                FlowDirection, TextAlignment, firstLineInParagraph: true, alwaysCollapsible: false,
                usual, TextWrapping, LineHeight, indent: 0, LetterSpacing),
            maxWidth: width);

        IReadOnlyList<Span> Spans(TextRunProperties properties)
        {
            var text = Text ?? "";
            // Half a letter, such as the first key of "ê", is shown but is not
            // in the text yet.
            var half = PreeditText ?? "";
            var cursor = Math.Clamp(CaretIndex, 0, text.Length);
            var (from, to) = (Math.Min(SelectionStart, SelectionEnd), Math.Max(SelectionStart, SelectionEnd));
            var selected = half == "" && ShowSelectionHighlight && SelectionForegroundBrush is { } brush
                ? Properties(brush)
                : properties;

            var spans = new List<Span>();
            var at = 0;
            foreach (var image in _images.Places)
            {
                AddWords(at, image.Open);
                AddHalf(image.Open);
                var isSelected = half == "" && ShowSelectionHighlight && from <= image.Open && to >= image.End;
                spans.Add(new(image.Length, new ImageTag(image, width, isSelected, this, properties)));
                at = image.End;
            }

            AddWords(at, text.Length);
            AddHalf(text.Length);
            // A drawn piece has no place for the cursor after it, so one at the
            // very end is followed by the end itself.
            if (spans[^1].Run is ImageTag)
                spans.Add(new(TextRun.DefaultTextSourceLength, new TextEndOfParagraph()));
            return spans;

            void AddWords(int start, int end)
            {
                foreach (var cut in half == "" ? new[] { from, to } : [cursor])
                {
                    if (cut <= start || cut >= end)
                        continue;
                    AddRun(start, cut);
                    start = cut;
                }

                AddRun(start, end);
            }

            void AddRun(int start, int end)
            {
                AddHalf(start);
                if (end > start)
                    Add(text.AsMemory(start, end - start), start >= from && end <= to ? selected : properties);
            }

            void AddHalf(int place)
            {
                if (half == "" || place != cursor)
                    return;
                Add(half.AsMemory(), Properties(Foreground, TextDecorations.Underline));
                half = "";
            }

            void Add(ReadOnlyMemory<char> words, TextRunProperties look) =>
                spans.Add(new(words.Length, new TextCharacters(words, look)));
        }
    }

    private GenericTextRunProperties Properties(IBrush? brush, TextDecorationCollection? decorations = null) => new(
        new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, decorations, brush,
        fontFeatures: FontFeatures);

    private readonly record struct Span(int Length, TextRun Run);

    private sealed class Source(IReadOnlyList<Span> spans) : ITextSource
    {
        // A line can begin in the middle of a span, but never of an image.
        public TextRun? GetTextRun(int textSourceIndex)
        {
            var start = 0;
            foreach (var (length, run) in spans)
            {
                var into = textSourceIndex - start;
                if (into < length)
                    return into > 0 && run is TextCharacters words
                        ? new TextCharacters(words.Text[into..], words.Properties!)
                        : run;
                start += length;
            }

            return null;
        }
    }

    /// <summary>An image, or what else has a tag, within a line: a sign for it, its name and how much of it is hidden.</summary>
    private sealed class ImageTag : DrawableTextRun
    {
        private const double Height = 24, Icon = 16, Edge = 8, Gap = 6, LetterSize = 14, WidestName = 260;

        private readonly WritingPresenter _box;
        private readonly bool _isSelected;
        private readonly double _zoom;
        private readonly Geometry? _icon;
        private readonly FormattedText _name;
        private readonly FormattedText _hidden;

        // Before it is made larger or smaller, as everything in it is drawn.
        private readonly Size _size;

        public ImageTag(ImagePlace image, double width, bool isSelected, WritingPresenter box, TextRunProperties around)
        {
            _box = box;
            _isSelected = isSelected;
            _zoom = box.Zoom;
            _icon = image.Kind switch
            {
                ImageKind.Molecule => box.MoleculeIcon,
                ImageKind.Graph => box.GraphIcon,
                ImageKind.Constant => box.ConstantIcon,
                _ => box.TagIcon,
            };
            Length = image.Length;
            Properties = around;

            _hidden = Words(image.HiddenText);
            var rest = 2 * Edge + Icon + Gap + (_hidden.Width > 0 ? 2 * Gap + _hidden.Width : 0);
            _name = Words(image.Label);
            _name.MaxLineCount = 1;
            _name.Trimming = TextTrimming.CharacterEllipsis;
            _name.MaxTextWidth = Math.Clamp(width / _zoom - rest, 1, WidestName);

            _size = new(Math.Min(rest + _name.Width, width / _zoom), Height);
            // Its middle where the middle of the small letters around it is.
            Baseline = _zoom * Height / 2 + around.FontRenderingEmSize * 0.3;

            FormattedText Words(string text) => new(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(box.FontFamily), LetterSize, box.TagForeground);
        }

        public override int Length { get; }

        public override TextRunProperties Properties { get; }

        public override Size Size => _size * _zoom;

        public override double Baseline { get; }

        public override void Draw(DrawingContext drawingContext, Point origin)
        {
            using var _ = drawingContext.PushTransform(
                Matrix.CreateScale(_zoom, _zoom) * Matrix.CreateTranslation(origin.X, origin.Y));

            // Without its own ground the colour of the selection shows.
            drawingContext.DrawRectangle(
                _isSelected ? null : _box.TagBackground, new Pen(_box.TagBorder),
                new RoundedRect(new Rect(_size).Deflate(0.5), 6));

            if (_icon is { } icon)
            {
                var size = Icon / 24;
                using (drawingContext.PushTransform(
                    Matrix.CreateScale(size, size) * Matrix.CreateTranslation(Edge, (Height - Icon) / 2)))
                    drawingContext.DrawGeometry(null, new Pen(_box.TagForeground, 2, lineCap: PenLineCap.Round), icon);
            }

            var x = Edge + Icon + Gap;
            drawingContext.DrawText(_name, new Point(x, (Height - _name.Height) / 2));
            if (_hidden.Width > 0)
            {
                x += _name.Width + Gap;
                drawingContext.DrawEllipse(_box.TagForeground, null, new Point(x, Height / 2), 1.5, 1.5);
                drawingContext.DrawText(_hidden, new Point(x + Gap, (Height - _hidden.Height) / 2));
            }
        }
    }
}

/// <summary>The images of a text, found once for each text.</summary>
internal sealed record ImagesInText(string Text, IReadOnlyList<ImagePlace> Places)
{
    public static readonly ImagesInText None = new("", []);

    public ImagesInText For(string? text)
    {
        text ??= "";
        if (text == Text)
            return this;

        // An image within another's label is part of that one.
        var places = new List<ImagePlace>();
        foreach (var image in text.Contains("![", StringComparison.Ordinal) || text.Contains('$') ? MarkdownReader.TagsIn(text) : [])
        {
            if (places.Count == 0 || image.Open >= places[^1].End)
                places.Add(image);
        }

        return new(text, places);
    }
}
