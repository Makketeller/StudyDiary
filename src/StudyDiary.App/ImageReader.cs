// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace StudyDiary.App;

/// <summary>
/// Reads an image file for the screen: turned the way the camera was held, no
/// wider than it is shown, and on paper where it is transparent. Avalonia's own
/// reader does none of it, so this asks SkiaSharp, the library Avalonia draws
/// with. Only this class and <see cref="PngPicture"/> name it.
/// </summary>
internal static class ImageReader
{
    // More than any camera makes. A small file can claim to be far larger, and
    // reading that would take all the memory there is.
    private const long MostPixels = 250_000_000;

    private static readonly SKColor DarkPaper = new(0x1E, 0x1E, 0x1E);

    /// <summary>Null when it is no image that can be read.</summary>
    public static ShownImage? Read(Stream file, int greatestWidth)
    {
        var content = new MemoryStream();
        file.CopyTo(content);
        content.Position = 0;
        using var pixels = ReadPixels(content, greatestWidth);
        if (pixels is null)
            return null;

        var bitmap = new Bitmap(
            PixelFormat.Bgra8888, AlphaFormat.Premul, pixels.GetPixels(),
            new PixelSize(pixels.Width, pixels.Height), new Vector(96, 96), pixels.RowBytes);
        // A picture that says it is finer than a screen is shown at the size it
        // means, with all its pixels for a screen that has them. One that says
        // it is coarser is not blown up.
        return new(bitmap, Math.Min(pixels.Width, PngPicture.WidthOf(content.ToArray()) ?? pixels.Width));
    }

    /// <summary>
    /// How large it would be shown, without reading its pixels. Null when it is no
    /// image that can be read.
    /// </summary>
    public static Size? SizeOf(Stream file)
    {
        var content = new MemoryStream();
        file.CopyTo(content);
        content.Position = 0;
        using var codec = SKCodec.Create(content);
        if (codec is null)
            return null;

        var size = TurnFor(codec.EncodedOrigin, codec.Info.Width, codec.Info.Height)
            .MapRect(new SKRect(0, 0, codec.Info.Width, codec.Info.Height));
        var width = Math.Min(size.Width, PngPicture.WidthOf(content.ToArray()) ?? size.Width);
        return new Size(width, width * size.Height / size.Width);
    }

    internal static SKBitmap? ReadPixels(Stream file, int greatestWidth)
    {
        using var data = SKData.Create(file);
        using var codec = data is null ? null : SKCodec.Create(data);
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > MostPixels)
            return null;

        using var stored = new SKBitmap(new SKImageInfo(
            codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul, SKColorSpace.CreateSrgb()));
        // What a file that broke off still has is shown.
        if (codec.GetPixels(stored.Info, stored.GetPixels()) is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            return null;

        var turn = TurnFor(codec.EncodedOrigin, stored.Width, stored.Height);
        var size = turn.MapRect(new SKRect(0, 0, stored.Width, stored.Height));
        var scale = Math.Min(1, greatestWidth / size.Width);

        var shown = new SKBitmap(stored.Info.WithSize(
            Math.Max(1, (int)Math.Round(size.Width * scale)),
            Math.Max(1, (int)Math.Round(size.Height * scale))));
        using var canvas = new SKCanvas(shown);
        using var image = SKImage.FromBitmap(stored);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(shown.Width / size.Width, shown.Height / size.Height);
        canvas.Concat(turn);
        // Averaging over all the pixels that become one: thin lines in a
        // figure would otherwise break up.
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        if (codec.Info.AlphaType != SKAlphaType.Opaque)
        {
            canvas.Flush();
            canvas.DrawColor(PaperFor(shown), SKBlendMode.DstOver);
        }

        return shown;
    }

    // Most figures with a clear background are drawn in black for a white page,
    // and a dark theme would hide them. White, then, except under one with
    // light lines and nothing dark in it, as made for a dark slide.
    private static SKColor PaperFor(SKBitmap image)
    {
        int seen = 0, dark = 0, light = 0;
        var bytes = image.GetPixelSpan();
        for (var i = 0; i < bytes.Length; i += image.BytesPerPixel)
        {
            var alpha = bytes[i + 3];
            if (alpha < 128)
                continue;

            // The colours are stored multiplied by alpha, so they are compared
            // with it: a quarter of the way to white, and three quarters.
            var lightness = (bytes[i] + bytes[i + 1] + bytes[i + 2]) / 3;
            seen++;
            if (lightness < alpha / 4)
                dark++;
            else if (lightness > alpha * 3 / 4)
                light++;
        }

        return light > seen / 100 && dark <= seen / 1000 ? DarkPaper : SKColors.White;
    }

    // The eight ways a camera can say it was held, as the EXIF standard
    // numbers them. Each puts the picture back with its corner at 0, 0.
    private static SKMatrix TurnFor(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight => new(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new(0, -1, height, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new(0, -1, height, -1, 0, width, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new(0, 1, 0, -1, 0, width, 0, 0, 1),
        _ => SKMatrix.Identity,
    };
}

/// <summary>An image for the screen.</summary>
/// <param name="Width">
/// How wide it is meant to be shown at most. The bitmap can have more pixels.
/// </param>
internal sealed record ShownImage(Bitmap Bitmap, double Width);
