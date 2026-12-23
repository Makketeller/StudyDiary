// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Text;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// A PDF as PDFium reads it: the only class that calls the engine
/// (ARCHITECTURE). The whole file is held in memory, so nothing keeps the
/// user's file from being moved or backed up while it is read.
/// </summary>
internal sealed class PdfiumDocument : IPdfDocument
{
    // A page takes a while to take apart and is asked for again at each step
    // of a zoom, so the latest few stay.
    private const int PagesKept = 8;

    // Beside the pixels of a very large page this is little; one picture may
    // not take all the memory there is.
    private const double MostPixels = 24_000_000;

    // One for the whole app: PDFium has one state for all its documents.
    private static readonly SemaphoreSlim Turn = new(1);

    private static bool _isReady;

    private readonly nint _file;
    private readonly nint _document;
    private readonly List<(int Number, nint Page)> _pages = [];
    private readonly ConcurrentDictionary<int, PageText> _texts = [];
    private readonly CancellationTokenSource _closing = new();

    private PdfiumDocument(nint file, nint document, ImmutableArray<PageSize> pages)
    {
        _file = file;
        _document = document;
        Pages = pages;
    }

    public ImmutableArray<PageSize> Pages { get; }

    /// <summary>
    /// A file that cannot be read throws, as every read of a file does. One
    /// that is read and is no PDF to show is refused.
    /// </summary>
    public static async Task<PdfOpening> OpenAsync(string path)
    {
        await Turn.WaitAsync();
        try
        {
            return await Task.Run(() => Open(path));
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return new PdfOpening.Refused("The part of StudyDiary that reads PDFs doesn't work on this computer.");
        }
        finally
        {
            Turn.Release();
        }
    }

    private static unsafe PdfOpening Open(string path)
    {
        if (!_isReady)
        {
            Pdfium.FPDF_InitLibrary();
            _isReady = true;
        }

        using var stream = File.OpenRead(path);
        var length = (nuint)stream.Length;
        var file = (byte*)NativeMemory.Alloc(length);
        nint document = 0;
        try
        {
            for (nuint read = 0; read < length;)
            {
                var rest = new Span<byte>(file + read, (int)Math.Min(length - read, 1 << 20));
                stream.ReadExactly(rest);
                read += (nuint)rest.Length;
            }

            document = Pdfium.FPDF_LoadMemDocument64(file, length, null);
            if (document == 0)
                return new PdfOpening.Refused(Pdfium.FPDF_GetLastError().Value is Pdfium.PasswordError or Pdfium.SecurityError
                    ? "It is locked with a password, which StudyDiary can't ask for."
                    : "It is damaged, or no PDF.");

            var pages = ImmutableArray.CreateBuilder<PageSize>();
            var count = Pdfium.FPDF_GetPageCount(document);
            for (var i = 0; i < count; i++)
            {
                Pdfium.Size size;
                var isKnown = Pdfium.FPDF_GetPageSizeByIndexF(document, i, &size) != 0
                    && size is { Width: > 0, Height: > 0 };
                pages.Add(isKnown ? new(size.Width, size.Height) : new(595, 842)); // A4, for one that is broken
            }

            if (count < 1)
                return new PdfOpening.Refused("It has no pages.");

            var opened = new PdfOpening.Opened(new PdfiumDocument((nint)file, document, pages.ToImmutable()));
            file = null; // the document's own from here
            document = 0;
            return opened;
        }
        finally
        {
            if (document != 0)
                Pdfium.FPDF_CloseDocument(document);
            NativeMemory.Free(file);
        }
    }

    // Everything the engine does goes through here: in turn, off the UI
    // thread, and not at all once the document is closed.
    private async Task<T> InTurnAsync<T>(Func<T> work, CancellationToken cancel)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancel, _closing.Token);
        await Turn.WaitAsync(either.Token);
        try
        {
            return await Task.Run(work, either.Token);
        }
        finally
        {
            Turn.Release();
        }
    }

    public async void Dispose()
    {
        if (_closing.IsCancellationRequested)
            return;

        // What waits is given up, what runs is finished, and only then does
        // the memory it reads from go.
        await _closing.CancelAsync();
        await Turn.WaitAsync();
        try
        {
            await Task.Run(Close);
        }
        finally
        {
            Turn.Release();
        }
    }

    private void Close()
    {
        foreach (var (_, page) in _pages)
            Pdfium.FPDF_ClosePage(page);
        _pages.Clear();
        Pdfium.FPDF_CloseDocument(_document);
        Free(_file);
    }

    private static unsafe void Free(nint memory) => NativeMemory.Free((void*)memory);

    // 0 for a page that is broken.
    private nint Page(int number)
    {
        var index = _pages.FindIndex(kept => kept.Number == number);
        var kept = index >= 0 ? _pages[index] : (number, Page: Pdfium.FPDF_LoadPage(_document, number - 1));
        if (index >= 0)
            _pages.RemoveAt(index);
        if (kept.Page == 0)
            return 0;

        _pages.Add(kept);
        if (_pages.Count > PagesKept)
        {
            Pdfium.FPDF_ClosePage(_pages[0].Page);
            _pages.RemoveAt(0);
        }

        return kept.Page;
    }

    // Drawing

    public Task DrawAsync(int page, PageRect part, Pixels target, CancellationToken cancel = default) =>
        InTurnAsync(() => { Draw(page, part, target); return true; }, cancel);

    private void Draw(int number, PageRect part, Pixels target)
    {
        var bitmap = Pdfium.FPDFBitmap_CreateEx(
            target.Width, target.Height, Pdfium.BgrxFormat, target.Address, target.Stride);
        try
        {
            Pdfium.FPDFBitmap_FillRect(bitmap, 0, 0, target.Width, target.Height, Pdfium.White);

            // The engine is told where the whole page would lie, and draws what
            // of it falls on the bitmap.
            var x = target.Width / part.Width;
            var y = target.Height / part.Height;
            var size = Pages[number - 1];
            if (Page(number) is var page and not 0)
                Pdfium.FPDF_RenderPageBitmap(
                    bitmap, page, (int)Math.Round(-part.Left * x), (int)Math.Round(-part.Top * y),
                    (int)Math.Round(size.Width * x), (int)Math.Round(size.Height * y), 0, Pdfium.WithAnnotations);
        }
        finally
        {
            Pdfium.FPDFBitmap_Destroy(bitmap);
        }
    }

    public Task<byte[]> CutOutAsync(int page, PageRect part, CancellationToken cancel = default) =>
        InTurnAsync(() => CutOut(page, part), cancel);

    private unsafe byte[] CutOut(int page, PageRect part)
    {
        var scale = Math.Min(PngPicture.PixelsAPoint, Math.Sqrt(MostPixels / (part.Width * part.Height)));
        var width = Math.Max(1, (int)Math.Round(part.Width * scale));
        var height = Math.Max(1, (int)Math.Round(part.Height * scale));
        var stride = width * 4;
        var pixels = NativeMemory.Alloc((nuint)height, (nuint)stride);
        try
        {
            var target = new Pixels((nint)pixels, width, height, stride);
            Draw(page, part, target);
            return PngPicture.Write(target);
        }
        finally
        {
            NativeMemory.Free(pixels);
        }
    }

    // Text

    public async Task<PageText> ReadTextAsync(int page, CancellationToken cancel = default) =>
        _texts.TryGetValue(page, out var text)
            ? text
            : _texts[page] = await InTurnAsync(() => ReadText(page), cancel);

    public Task<string> ReadWordsAsync(int page, CancellationToken cancel = default) =>
        InTurnAsync(() => ReadText(page).Words, cancel);

    private unsafe PageText ReadText(int number)
    {
        var page = Page(number);
        var text = page == 0 ? 0 : Pdfium.FPDFText_LoadPage(page);
        if (text == 0)
            return PageText.Empty;

        try
        {
            var toShown = new Placing(page, Pages[number - 1]);
            var count = Pdfium.FPDFText_CountChars(text);
            var letters = ImmutableArray.CreateBuilder<PageLetter>(Math.Max(0, count));
            for (var i = 0; i < count; i++)
            {
                var isHyphen = Pdfium.FPDFText_IsHyphen(text, i) == 1;
                var code = Pdfium.FPDFText_GetUnicode(text, i);

                Pdfium.Rectangle box;
                double x = 0, y = 0;
                var hasPlace = Pdfium.FPDFText_GetLooseCharBox(text, i, &box) != 0
                    && Pdfium.FPDFText_GetCharOrigin(text, i, &x, &y) != 0;
                var place = hasPlace
                    ? PageRect.Between(toShown.Place(box.Left, box.Top), toShown.Place(box.Right, box.Bottom))
                    : default;
                var baseline = hasPlace ? toShown.Place(x, y).Y : 0;

                // A sign past the first 65536 of Unicode is two characters in .NET,
                // and usually comes from the engine as the same two.
                var characters = isHyphen ? "-"
                    : code <= char.MaxValue ? ((char)code).ToString()
                    : Rune.TryCreate(code, out var rune) ? rune.ToString()
                    : "\uFFFD";
                foreach (var character in characters)
                    letters.Add(new(character, place, baseline, BreaksWord: isHyphen));
            }

            // Half of such a pair is no text, and could not be saved.
            for (var i = 0; i < letters.Count; i++)
            {
                if (i + 1 < letters.Count && char.IsSurrogatePair(letters[i].Character, letters[i + 1].Character))
                    i++;
                else if (char.IsSurrogate(letters[i].Character))
                    letters[i] = letters[i] with { Character = '\uFFFD' };
            }

            return new PageText(letters.ToImmutable());
        }
        finally
        {
            Pdfium.FPDFText_ClosePage(text);
        }
    }

    // From a PDF's own coordinates to points from the top left of the page as
    // it is shown, which may be turned or cut to a part. The engine knows how,
    // but answers in whole pixels, so it is asked once, for a large page.
    private readonly unsafe struct Placing
    {
        private const int Scale = 64;

        private readonly double _x0, _xx, _xy, _y0, _yx, _yy;

        public Placing(nint page, PageSize size)
        {
            const double Far = 1000;
            var (width, height) = ((int)(size.Width * Scale), (int)(size.Height * Scale));
            int x0, y0, x1, y1, x2, y2;
            Pdfium.FPDF_PageToDevice(page, 0, 0, width, height, 0, 0, 0, &x0, &y0);
            Pdfium.FPDF_PageToDevice(page, 0, 0, width, height, 0, Far, 0, &x1, &y1);
            Pdfium.FPDF_PageToDevice(page, 0, 0, width, height, 0, 0, Far, &x2, &y2);

            (_x0, _y0) = (x0 / (double)Scale, y0 / (double)Scale);
            (_xx, _yx) = ((x1 - x0) / (Far * Scale), (y1 - y0) / (Far * Scale));
            (_xy, _yy) = ((x2 - x0) / (Far * Scale), (y2 - y0) / (Far * Scale));
        }

        public PagePoint Place(double x, double y) =>
            new(_x0 + _xx * x + _xy * y, _y0 + _yx * x + _yy * y);
    }
}
