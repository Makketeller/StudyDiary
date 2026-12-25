// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The colours of heights and strengths, made from the theme's own, so that
/// every theme has them. Each list goes from the first colour to the last in
/// steps that look alike, and a colour is four bytes: opacity, red, green and
/// blue.
/// </summary>
public sealed class GraphColours
{
    private const int Count = 256;

    /// <param name="accent">Whose hue they get.</param>
    /// <param name="card">What they lie on. It says whether the theme is dark.</param>
    public GraphColours(uint accent, uint card)
    {
        var (hue, under) = (Lab.Of(accent), Lab.Of(card));
        var isDark = under.Light < 0.5;
        // From what stands out least to what stands out most.
        OneSide = isDark
            ? Ramp(hue.At(0.38, 0.045), hue.At(0.64, 0.1), hue.At(0.94, 0.06))
            : Ramp(hue.At(0.91, 0.035), hue.At(0.67, 0.1), hue.At(0.32, 0.07));
        // The palest is still seen as a thin line.
        Strength = isDark
            ? Ramp(hue.At(0.48, 0.05), hue.At(0.72, 0.1), hue.At(0.97, 0.04))
            : Ramp(hue.At(0.81, 0.06), hue.At(0.58, 0.1), hue.At(0.31, 0.06));
        // Blue and orange in every theme: people who mix up red and green tell them apart.
        TwoSides = isDark
            ? Ramp(Lab.Of(0xFF8FABFF), Lab.Of(0xFF4B66BD), under.At(0.31, 0.015), Lab.Of(0xFFB0602E), Lab.Of(0xFFFFB283))
            : Ramp(Lab.Of(0xFF1F45B8), Lab.Of(0xFF8EA6EC), under.At(0.955, 0.008), Lab.Of(0xFFEBA477), Lab.Of(0xFFA83E08));
    }

    /// <summary>For heights that are all on one side of 0, or nearly.</summary>
    public ImmutableArray<uint> OneSide { get; }

    /// <summary>For heights on both sides of 0, which has the middle one.</summary>
    public ImmutableArray<uint> TwoSides { get; }

    /// <summary>For how strong a vector is.</summary>
    public ImmutableArray<uint> Strength { get; }

    /// <summary>The list for a field.</summary>
    public ImmutableArray<uint> For(FieldPlot plot)
    {
        ArgumentNullException.ThrowIfNull(plot);

        return plot.HasTwoSides ? TwoSides : OneSide;
    }

    /// <param name="part">From 0 for the first to 1 for the last.</param>
    public static uint At(ImmutableArray<uint> colours, double part) => colours[(int)(Math.Clamp(part, 0, 1) * (Count - 1) + 0.5)];

    private static ImmutableArray<uint> Ramp(params Lab[] stops) =>
    [
        .. Enumerable.Range(0, Count).Select(i =>
        {
            var at = i / (double)(Count - 1) * (stops.Length - 1);
            var before = Math.Min((int)at, stops.Length - 2);
            return stops[before].Towards(stops[before + 1], at - before).ToColour();
        }),
    ];

    /// <summary>
    /// A colour in OKLab (Björn Ottosson, 2020), whose numbers are about how
    /// bright and how colourful it looks. Halfway between two of them looks
    /// halfway, which it does not with red, green and blue.
    /// </summary>
    private readonly record struct Lab(double Light, double A, double B)
    {
        public static Lab Of(uint colour)
        {
            var (r, g, b) = (Linear(colour >> 16), Linear(colour >> 8), Linear(colour));
            var l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
            var m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
            var s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
            return new(
                0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);

            static double Linear(uint channel) =>
                (channel & 0xFF) / 255.0 is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        /// <summary>The same hue, as light and at most as colourful as asked for. Grey stays grey.</summary>
        public Lab At(double light, double most)
        {
            var colourful = Math.Sqrt(A * A + B * B);
            var part = colourful == 0 ? 0 : Math.Min(1, most / colourful);
            return new(light, A * part, B * part);
        }

        public Lab Towards(Lab other, double part) =>
            new(Light + (other.Light - Light) * part, A + (other.A - A) * part, B + (other.B - B) * part);

        public uint ToColour()
        {
            var l = Math.Pow(Light + 0.3963377774 * A + 0.2158037573 * B, 3);
            var m = Math.Pow(Light - 0.1055613458 * A - 0.0638541728 * B, 3);
            var s = Math.Pow(Light - 0.0894841775 * A - 1.2914855480 * B, 3);
            return 0xFF000000
                | Channel(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s) << 16
                | Channel(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s) << 8
                | Channel(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s);

            static uint Channel(double linear)
            {
                var c = Math.Clamp(linear, 0, 1);
                return (uint)Math.Round(255 * (c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055));
            }
        }
    }
}
