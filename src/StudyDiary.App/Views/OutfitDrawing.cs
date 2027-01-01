// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Where a piece of an outfit is worn, from the back to the front.</summary>
internal enum OutfitLayer
{
    Back,
    Body,
    Front,
    Eyes,
    Hat,
}

/// <summary>
/// What an <see cref="Outfit"/> looks like, in the measures of <see cref="Puff"/>.
/// The shapes are in <c>outfits.txt</c>, which says at its top how to read them.
/// </summary>
/// <param name="HidesTuft">Whether the tuft on Puff's head is under it.</param>
/// <param name="IsThrown">Whether the hat comes off.</param>
/// <param name="FramesTheFace">Whether the hat has a hole for the face, which it has to turn with.</param>
internal sealed record OutfitDrawing(
    bool HidesTuft, bool IsThrown, bool FramesTheFace, ILookup<OutfitLayer, OutfitDrawing.Shape> Shapes)
{
    internal sealed class Shape(IImmutableSolidColorBrush? fill, ImmutablePen? line, string path)
    {
        // Only once it is worn: most outfits never are.
        private readonly Lazy<Geometry> _path = new(() => Geometry.Parse(path));

        public void Draw(DrawingContext context) => context.DrawGeometry(fill, line, _path.Value);
    }

    private static readonly OutfitDrawing Nothing = new(
        HidesTuft: false, IsThrown: false, FramesTheFace: false, Array.Empty<Shape>().ToLookup(_ => OutfitLayer.Back));

    private static readonly Lazy<IReadOnlyDictionary<string, OutfitDrawing>> LazyAll = new(() =>
    {
        using var file = typeof(OutfitDrawing).Assembly.GetManifestResourceStream("outfits.txt")!;
        using var reader = new StreamReader(file);
        return Read(reader.ReadToEnd());
    });

    /// <summary>Every outfit there is a drawing of, by its key.</summary>
    internal static IReadOnlyDictionary<string, OutfitDrawing> All => LazyAll.Value;

    public static OutfitDrawing Of(Outfit outfit) => outfit == Outfit.None ? Nothing : All[outfit.Key];

    public void Draw(DrawingContext context, OutfitLayer layer)
    {
        foreach (var shape in Shapes[layer])
            shape.Draw(context);
    }

    private static Dictionary<string, OutfitDrawing> Read(string text)
    {
        var all = new Dictionary<string, OutfitDrawing>();
        foreach (var outfit in text.Split("\n= ").Skip(1))
        {
            var lines = outfit.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var words = lines[0].Split(' ');
            all.Add(words[0], new(
                words.Contains("no-tuft"), words.Contains("throws"), words.Contains("framed"),
                lines.Skip(1).Select(ReadShape).ToLookup(shape => shape.Layer, shape => shape.Shape)));
        }

        return all;
    }

    private static (OutfitLayer Layer, Shape Shape) ReadShape(string line)
    {
        // The path is the last of the six, and has spaces of its own.
        if (line.Split(' ', 6) is not [var layer, var fill, var pen, var width, var ends, var path])
            throw new FormatException($"Not a shape: {line}");

        return (
            Enum.Parse<OutfitLayer>(layer, ignoreCase: true),
            new(
                fill == "-" ? null : Colour(fill),
                pen == "-" ? null : new ImmutablePen(
                    Colour(pen), double.Parse(width, CultureInfo.InvariantCulture),
                    lineCap: ends == "flat" ? PenLineCap.Flat : PenLineCap.Round, lineJoin: PenLineJoin.Round),
                path));
    }

    private static ImmutableSolidColorBrush Colour(string colour) => new(Color.Parse(colour));
}
