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

namespace StudyDiary.App.Views;

/// <summary>
/// A picture whose every dot the app sets itself. It is drawn again only when
/// something about it is new, and keeps its memory as long as its size stays.
/// </summary>
internal sealed class PixelPicture : IDisposable
{
    /// <param name="dots">Line by line from the top, four bytes each: opacity, red, green and blue.</param>
    public delegate void Drawing(Span<uint> dots, int width, int height);

    private WriteableBitmap? _bitmap;
    private object? _shown;

    /// <param name="what">What it shows. The same again is not drawn again.</param>
    public unsafe WriteableBitmap Show(PixelSize size, object what, Drawing draw)
    {
        if (_bitmap?.PixelSize != size)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            _shown = null;
        }

        if (!what.Equals(_shown))
        {
            // The bitmap's memory is not .NET's, so it comes as a bare address.
            // A Span around it knows how long it is, and nothing is written outside.
            using var memory = _bitmap.Lock();
            draw(new Span<uint>((void*)memory.Address, size.Width * size.Height), size.Width, size.Height);
            _shown = what;
        }

        return _bitmap;
    }

    public void Dispose()
    {
        _bitmap?.Dispose();
        (_bitmap, _shown) = (null, null);
    }
}
