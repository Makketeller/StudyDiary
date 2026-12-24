// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Runtime.InteropServices;
using SkiaSharp;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

public class PngPictureShould
{
    private static byte[] APicture(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        Array.Fill(pixels, (byte)200);
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            return PngPicture.Write(new Pixels(handle.AddrOfPinnedObject(), width, height, width * 4));
        }
        finally
        {
            handle.Free();
        }
    }

    [Fact]
    public void WriteAPictureOthersCanRead()
    {
        using var picture = SKBitmap.Decode(APicture(30, 20));

        Assert.Equal((30, 20), (picture.Width, picture.Height));
        Assert.Equal(new SKColor(200, 200, 200), picture.GetPixel(10, 10));
    }

    [Fact]
    public void SayHowLargeItIsMeantToBe() =>
        // 288 pixels to an inch, on a screen of 96.
        Assert.Equal(100, PngPicture.WidthOf(APicture(300, 20))!.Value, tolerance: 0.1);

    // The number is from zlib's own CRC-32 of the same bytes, for 11339 pixels
    // to a metre. Some programs refuse a PNG with a wrong one.
    [Fact]
    public void EndThePartAboutItsSizeWithTheRightCheck()
    {
        var part = APicture(30, 20).AsSpan(33, 21);

        Assert.Equal("pHYs"u8.ToArray(), part[4..8].ToArray());
        Assert.Equal([0xA5, 0x3D, 0x96, 0xA9], part[17..].ToArray());
    }

    [Fact]
    public void KnowNoSizeOfAPictureThatDoesNotSay()
    {
        using var bitmap = new SKBitmap(30, 20);

        Assert.Null(PngPicture.WidthOf(bitmap.Encode(SKEncodedImageFormat.Png, 100).ToArray()));
        Assert.Null(PngPicture.WidthOf(bitmap.Encode(SKEncodedImageFormat.Jpeg, 90).ToArray()));
        Assert.Null(PngPicture.WidthOf([]));
    }

    // A file can break off anywhere, or say its parts are longer than it is.
    [Fact]
    public void ReadABrokenPictureWithoutFailing()
    {
        var picture = APicture(30, 20);
        for (var length = 0; length < picture.Length; length++)
            _ = PngPicture.WidthOf(picture.AsSpan(0, length));

        picture[33] = picture[34] = 0xFF;
        picture[37] = (byte)'x';
        Assert.Null(PngPicture.WidthOf(picture));
    }
}
