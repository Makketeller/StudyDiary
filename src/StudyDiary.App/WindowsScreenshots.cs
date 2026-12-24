// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using StudyDiary.App.ViewModels;
using StudyDiary.App.Views;

namespace StudyDiary.App;

/// <summary>
/// Screenshots on Windows: a picture of every screen is put over that screen,
/// and the user marks a part of it. Windows' own tool gives its pictures only
/// to apps from a package, which this one is not.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsScreenshots(Window window) : IScreenshots
{
    public async Task<NewImage?> TakeAsync()
    {
        var part = await OutOfTheWay.WhileAsync(window, () => ScreenPartWindow.AskAsync(
            [.. window.Screens.All.Select(screen => (screen, PictureOf(screen.Bounds)))]));
        return part is null
            ? null
            : new NewImage("Screenshot", () => Task.FromResult<Stream>(new MemoryStream(part)));
    }

    private static Bitmap PictureOf(PixelRect part)
    {
        var pixels = Read(part);
        var pinned = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            return new Bitmap(
                PixelFormats.Bgr32, AlphaFormat.Opaque, pinned.AddrOfPinnedObject(), part.Size,
                new Vector(96, 96), part.Width * BytesPerPixel);
        }
        finally
        {
            pinned.Free();
        }
    }

    private const int BytesPerPixel = 4;

    /// <summary>What is on this part of the screens: rows from the top, four bytes a pixel.</summary>
    internal static byte[] Read(PixelRect part)
    {
        const uint Copy = 0x00CC0020;
        const uint PlainColours = 0;

        // Windows draws on "device contexts", and what is on the screen is
        // copied from the screen's to one in memory.
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var picture = CreateCompatibleBitmap(screen, part.Width, part.Height);
        var before = SelectObject(memory, picture);
        try
        {
            var isCopied = BitBlt(memory, 0, 0, part.Width, part.Height, screen, part.X, part.Y, Copy);
            SelectObject(memory, before);

            var format = new PictureFormat
            {
                Size = (uint)Marshal.SizeOf<PictureFormat>(),
                Width = part.Width,
                // Below zero for the top row first.
                Height = -part.Height,
                Planes = 1,
                BitsPerPixel = 8 * BytesPerPixel,
            };
            var pixels = new byte[part.Width * part.Height * BytesPerPixel];
            return isCopied
                && GetDIBits(memory, picture, 0, (uint)part.Height, pixels, ref format, PlainColours) == part.Height
                ? pixels
                : throw new IOException("Windows didn't give a picture of the screen.");
        }
        finally
        {
            DeleteObject(picture);
            DeleteDC(memory);
            ReleaseDC(0, screen);
        }
    }

    // Windows calls it BITMAPINFOHEADER.
    [StructLayout(LayoutKind.Sequential)]
    private struct PictureFormat
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitsPerPixel;
        public uint Compression;
        public uint ImageSize;
        public int HorizontalPixelsPerMetre;
        public int VerticalPixelsPerMetre;
        public uint ColoursUsed;
        public uint ColoursNeeded;
    }

    [LibraryImport("user32")]
    private static partial nint GetDC(nint window);

    [LibraryImport("user32")]
    private static partial int ReleaseDC(nint window, nint context);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleDC(nint context);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint context);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleBitmap(nint context, int width, int height);

    [LibraryImport("gdi32")]
    private static partial nint SelectObject(nint context, nint item);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint item);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(
        nint to, int x, int y, int width, int height, nint from, int fromX, int fromY, uint how);

    [LibraryImport("gdi32")]
    private static partial int GetDIBits(
        nint context, nint bitmap, uint firstRow, uint rows, [Out] byte[] pixels,
        ref PictureFormat format, uint colours);
}
