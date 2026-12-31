// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using SkiaSharp;

namespace StudyDiary.App.Tests;

public class ImageReaderShould
{
    // Wider than high, with its top left corner red and the rest blue.
    private static byte[] AnImage(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Blue);
        canvas.DrawRect(0, 0, width / 2f, height / 2f, new SKPaint { Color = SKColors.Red });
        canvas.Flush();
        return bitmap.Encode(format, 95).ToArray();
    }

    // What a camera adds right after a JPEG's first two bytes: an EXIF part
    // that holds only how it was held.
    private static byte[] HeldAs(byte[] jpeg, byte orientation) =>
    [
        .. jpeg[..2],
        0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8,
        .. "MM"u8, 0, 42, 0, 0, 0, 8,
        0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, orientation, 0, 0,
        0, 0, 0, 0,
        .. jpeg[2..],
    ];

    private static bool IsRed(SKBitmap image, double x, double y)
    {
        var colour = image.GetPixel((int)(image.Width * x), (int)(image.Height * y));
        return colour.Red > 200 && colour.Blue < 60;
    }

    [Fact]
    public void KeepASmallImageAsItIs()
    {
        using var image = ImageReader.ReadPixels(
            new MemoryStream(AnImage(80, 40, SKEncodedImageFormat.Png)), greatestWidth: 100);

        Assert.Equal((80, 40), (image!.Width, image.Height));
        Assert.True(IsRed(image, 0.25, 0.25));
        Assert.False(IsRed(image, 0.75, 0.25));
    }

    [Fact]
    public void ShrinkALargeImageToTheWidthAskedFor()
    {
        using var image = ImageReader.ReadPixels(
            new MemoryStream(AnImage(800, 400, SKEncodedImageFormat.Png)), greatestWidth: 100);

        Assert.Equal((100, 50), (image!.Width, image.Height));
    }

    // Where the corner that was at the top left ends up, for each of the eight
    // ways EXIF numbers.
    [Theory]
    [InlineData(1, 80, 40, 0.25, 0.25)]
    [InlineData(2, 80, 40, 0.75, 0.25)]
    [InlineData(3, 80, 40, 0.75, 0.75)]
    [InlineData(4, 80, 40, 0.25, 0.75)]
    [InlineData(5, 40, 80, 0.25, 0.25)]
    [InlineData(6, 40, 80, 0.75, 0.25)]
    [InlineData(7, 40, 80, 0.75, 0.75)]
    [InlineData(8, 40, 80, 0.25, 0.75)]
    public void TurnAPhotoTheWayTheCameraWasHeld(byte orientation, int width, int height, double x, double y)
    {
        var photo = HeldAs(AnImage(80, 40, SKEncodedImageFormat.Jpeg), orientation);

        using var image = ImageReader.ReadPixels(new MemoryStream(photo), greatestWidth: 100);

        Assert.Equal((width, height), (image!.Width, image.Height));
        Assert.True(IsRed(image, x, y));
        Assert.False(IsRed(image, 1 - x, 1 - y));
    }

    // A frame and a filled part on a clear background, as a plot is saved.
    private static byte[] AFigure(string frame, string fill)
    {
        using var bitmap = new SKBitmap(200, 100);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawRect(60, 30, 80, 40, new SKPaint { Color = SKColor.Parse(fill) });
        canvas.DrawRect(20, 10, 160, 80, new SKPaint { Color = SKColor.Parse(frame), IsStroke = true, StrokeWidth = 2 });
        canvas.Flush();
        return bitmap.Encode(SKEncodedImageFormat.Png, 100).ToArray();
    }

    [Theory]
    [InlineData("#000000", "#1F77B4", true)]
    [InlineData("#000000", "#FFFFFF", true)]
    [InlineData("#1F77B4", "#1F77B4", true)]
    [InlineData("#FFFFFF", "#FFFFFF", false)]
    [InlineData("#FFFFFF", "#8DD3C7", false)]
    public void PutAFigureWithAClearBackgroundOnPaperThatShowsIt(string frame, string fill, bool isWhite)
    {
        using var image = ImageReader.ReadPixels(new MemoryStream(AFigure(frame, fill)), greatestWidth: 300);

        var paper = image!.GetPixel(5, 5);
        Assert.Equal(255, paper.Alpha);
        Assert.Equal(isWhite, paper == SKColors.White);
        Assert.Equal(SKColor.Parse(fill), image.GetPixel(100, 50));
    }

    [Fact]
    public void GiveUpOnWhatIsNoImage() =>
        Assert.Null(ImageReader.ReadPixels(new MemoryStream("no image at all"u8.ToArray()), greatestWidth: 100));

    [Fact]
    public void KnowHowLargeAnImageIsWithoutReadingItsPixels() =>
        Assert.Equal(
            new Avalonia.Size(800, 400),
            ImageReader.SizeOf(new MemoryStream(AnImage(800, 400, SKEncodedImageFormat.Png))));

    [Fact]
    public void KnowTheSizeOfAPhotoTheWayItWasHeld() =>
        Assert.Equal(
            new Avalonia.Size(40, 80),
            ImageReader.SizeOf(new MemoryStream(HeldAs(AnImage(80, 40, SKEncodedImageFormat.Jpeg), orientation: 6))));

    [Fact]
    public void KnowNoSizeOfWhatIsNoImage() =>
        Assert.Null(ImageReader.SizeOf(new MemoryStream("Only words"u8.ToArray())));
}
