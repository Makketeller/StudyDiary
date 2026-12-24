// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Buffers.Binary;
using SkiaSharp;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// A picture cut out of a page, as a PNG that says how large it is on paper.
/// Without that, a small formula drawn sharp enough for a good screen would be
/// shown several times too large.
/// </summary>
internal static class PngPicture
{
    /// <summary>
    /// How many pixels a picture has for each point on the page: 360 to an
    /// inch, enough for the double sizes of a good screen.
    /// </summary>
    public const double PixelsAPoint = 5;

    /// <summary>
    /// How much larger than on paper it is shown, so that ten-point text comes
    /// out as large as the diary's own.
    /// </summary>
    private const double Enlarged = 1.25;

    private const double InchesAMetre = 1 / 0.0254;

    private static ReadOnlySpan<byte> Start => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    // A PNG starts with 8 bytes that say so and a part of 25 with its size.
    private const int AfterHeader = 33;

    public static byte[] Write(Pixels pixels)
    {
        var info = new SKImageInfo(pixels.Width, pixels.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var image = SKImage.FromPixels(info, pixels.Address, pixels.Stride);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return WithDensity(png.ToArray(), PixelsAPoint * 72 / Enlarged);
    }

    /// <summary>
    /// How wide a PNG says it is, in units of 96 to an inch. Null when it is no
    /// PNG or does not say.
    /// </summary>
    public static double? WidthOf(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(Start) || file.Length < AfterHeader)
            return null;

        // Each part is its length, a name of four letters, that much content
        // and a check. The one about size comes before the picture itself.
        for (long at = 8; at + 21 <= file.Length;)
        {
            var part = file[(int)at..];
            var name = part[4..8];
            if (name.SequenceEqual("pHYs"u8))
            {
                var perMetre = BinaryPrimitives.ReadUInt32BigEndian(part[8..]);
                return part[16] == 1 && perMetre > 0
                    ? BinaryPrimitives.ReadUInt32BigEndian(file[16..]) * InchesAMetre * 96 / perMetre
                    : null;
            }

            if (name.SequenceEqual("IDAT"u8))
                return null;

            at += 12 + (long)BinaryPrimitives.ReadUInt32BigEndian(part);
        }

        return null;
    }

    private static byte[] WithDensity(byte[] png, double density)
    {
        Span<byte> part = stackalloc byte[21];
        BinaryPrimitives.WriteUInt32BigEndian(part, 9);
        "pHYs"u8.CopyTo(part[4..]);
        var perMetre = (uint)Math.Round(density * InchesAMetre);
        BinaryPrimitives.WriteUInt32BigEndian(part[8..], perMetre);
        BinaryPrimitives.WriteUInt32BigEndian(part[12..], perMetre);
        part[16] = 1; // per metre
        BinaryPrimitives.WriteUInt32BigEndian(part[17..], Check(part[4..17]));
        return [.. png.AsSpan(0, AfterHeader), .. part, .. png.AsSpan(AfterHeader)];
    }

    // The CRC-32 every part of a PNG ends with. .NET has one only as a package.
    private static uint Check(ReadOnlySpan<byte> bytes)
    {
        var check = 0xFFFFFFFF;
        foreach (var value in bytes)
        {
            check ^= value;
            for (var bit = 0; bit < 8; bit++)
                check = (check & 1) == 0 ? check >> 1 : 0xEDB88320 ^ (check >> 1);
        }

        return ~check;
    }
}
