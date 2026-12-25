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
using System.Text.RegularExpressions;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// A PDF as PDFium reads it: the only class that calls the engine
/// (ARCHITECTURE). The whole file is held in memory, so nothing keeps the
/// user's file from being moved or backed up while it is read.
/// </summary>
internal sealed partial class PdfiumDocument : IPdfDocument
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
    public static async Task<PdfOpening> OpenAsync(string path, string? password = null)
    {
        await Turn.WaitAsync();
        try
        {
            return await Task.Run(() => Open(path, password));
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return new PdfOpening.Refused("The part of Inse that reads PDFs doesn't work on this computer.");
        }
        finally
        {
            Turn.Release();
        }
    }

    private static unsafe PdfOpening Open(string path, string? password)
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

            // C's texts end with a zero, which GetBytes does not add.
            fixed (byte* key = password is null ? null : Encoding.UTF8.GetBytes(password + '\0'))
                document = Pdfium.FPDF_LoadMemDocument64(file, length, key);
            if (document == 0)
                return Pdfium.FPDF_GetLastError().Value switch
                {
                    Pdfium.PasswordError => new PdfOpening.Locked(),
                    Pdfium.SecurityError => new PdfOpening.Refused("It is locked in a way Inse doesn't know."),
                    _ => new PdfOpening.Refused("It is damaged, or no PDF."),
                };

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

    public Task<byte[]> CutOutAsync(ImmutableArray<PagePart> parts, CancellationToken cancel = default) =>
        InTurnAsync(() => CutOut(parts), cancel);

    // The parts of one paragraph, under each other as in one column.
    private unsafe byte[] CutOut(ImmutableArray<PagePart> parts)
    {
        var points = (Width: parts.Max(part => part.Area.Width), Height: parts.Sum(part => part.Area.Height));
        var scale = Math.Min(PngPicture.PixelsAPoint, Math.Sqrt(MostPixels / (points.Width * points.Height)));
        var heights = parts.Select(part => Pixels(part.Area.Height)).ToList();
        var width = Pixels(points.Width);
        var stride = width * 4;
        var pixels = (byte*)NativeMemory.Alloc((nuint)heights.Sum(), (nuint)stride);
        try
        {
            // White beside the narrower ones too.
            new Span<uint>(pixels, width * heights.Sum()).Fill(Pdfium.White);
            var top = pixels;
            foreach (var (part, height) in parts.Zip(heights))
            {
                Draw(part.Page, part.Area, new Pixels((nint)top, Pixels(part.Area.Width), height, stride));
                top += (long)height * stride;
            }

            return PngPicture.Write(new Pixels((nint)pixels, width, heights.Sum(), stride));
        }
        finally
        {
            NativeMemory.Free(pixels);
        }

        int Pixels(double length) => Math.Max(1, (int)Math.Round(length * scale));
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
            var fonts = new Fonts(text);
            List<PageRect>? bars = null;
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
                var font = hasPlace ? fonts.At(i) : default;

                // A sign past the first 65536 of Unicode is two characters in .NET,
                // and usually comes from the engine as the same two.
                var characters = isHyphen ? "-"
                    : code <= char.MaxValue ? TexLetters.Read(font.Letters, (char)code).ToString()
                    : Rune.TryCreate(code, out var rune) ? rune.ToString()
                    : "\uFFFD";
                PageRect? ink = null;
                double left, right, bottom, top;
                var isRoot = characters[0] is FormulaInText.Root;
                if ((font.IsMath || isRoot) && Pdfium.FPDFText_GetCharBox(text, i, &left, &right, &bottom, &top) != 0)
                    ink = PageRect.Between(toShown.Place(left, top), toShown.Place(right, bottom));
                // Its bar is no letter, but a line that is drawn after it.
                if (isRoot && ink is { } sign && (bars ??= Bars(page, toShown)).Find(bar => IsBarOf(sign, bar)) is { Width: > 0 } bar)
                    ink = sign.Union(bar);
                var fontNumber = JoinedLetters.CanBe(characters[0]) ? fonts.NumberAt(i) : 0;
                foreach (var character in characters)
                    letters.Add(new(character, place, baseline, BreaksWord: isHyphen, font.IsMath, ink, fontNumber));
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

    // The thin lines that lie flat on a page.
    private static unsafe List<PageRect> Bars(nint page, Placing toShown)
    {
        const double Thickest = 2;
        var bars = new List<PageRect>();
        var count = Pdfium.FPDFPage_CountObjects(page);
        for (var i = 0; i < count; i++)
        {
            var drawn = Pdfium.FPDFPage_GetObject(page, i);
            float left, bottom, right, top;
            if (Pdfium.FPDFPageObj_GetType(drawn) != Pdfium.IsAPath
                || Pdfium.FPDFPageObj_GetBounds(drawn, &left, &bottom, &right, &top) == 0)
                continue;

            var bar = PageRect.Between(toShown.Place(left, top), toShown.Place(right, bottom));
            if (bar.Height < Thickest && bar.Width > Thickest)
                bars.Add(bar);
        }

        return bars;
    }

    private static bool IsBarOf(PageRect root, PageRect bar) =>
        Math.Abs(bar.Left - root.Right) < 0.2 * root.Height && Math.Abs(bar.CentreY - root.Top) < 0.2 * root.Height;

    // The fonts of TeX, Word and the publishers for signs and variables. Text
    // is never set in them, so they tell a formula from words.
    [GeneratedRegex("Math|Symbol|CM(MI|SY|EX|BSY|MIB)|MS[AB]M|EUF[MB]|EUS[MB]|RSFS|MT(MI|SY|EX)|[TP]X(MI|SY|EX)|LM(MI|SY|EX)", RegexOptions.IgnoreCase)]
    private static partial Regex MathFont();

    /// <param name="Letters">See <see cref="TexLetters"/>. Null for most fonts.</param>
    private readonly record struct Font(bool IsMath, string? Letters);

    // A name is asked for at each letter, and is mostly that of the one before.
    private unsafe struct Fonts(nint text)
    {
        private const int Longest = 128;

        private byte[] _last = [];
        private Font _font;
        private readonly List<nint> _numbered = [];

        public Font At(int letter)
        {
            var name = stackalloc byte[Longest];
            var length = (int)Pdfium.FPDFText_GetFontInfo(text, letter, name, new CULong(Longest), null).Value;
            if (length is < 1 or > Longest)
                return default;

            var bytes = new ReadOnlySpan<byte>(name, length - 1);
            if (!bytes.SequenceEqual(_last))
            {
                var words = Encoding.UTF8.GetString(bytes);
                (_last, _font) = (bytes.ToArray(), new(MathFont().IsMatch(words), TexLetters.Of(words)));
            }

            return _font;
        }

        // For fonts without a name too, which a browser's PDFs have.
        public readonly int NumberAt(int letter)
        {
            var writing = Pdfium.FPDFText_GetTextObject(text, letter);
            var font = writing == 0 ? 0 : Pdfium.FPDFTextObj_GetFont(writing);
            if (!_numbered.Contains(font))
                _numbered.Add(font);
            return _numbered.IndexOf(font) + 1;
        }
    }

    // Links and the table of contents

    // A PDF can be made to have any number, or to go round in circles.
    private const int MostItems = 5000;
    private const int GreatestDepth = 20;

    public Task<ImmutableArray<PageLink>> ReadLinksAsync(int page, CancellationToken cancel = default) =>
        InTurnAsync(() => ReadLinks(page), cancel);

    private unsafe ImmutableArray<PageLink> ReadLinks(int number)
    {
        var page = Page(number);
        if (page == 0)
            return [];

        var links = ImmutableArray.CreateBuilder<PageLink>();
        var toShown = new Placing(page, Pages[number - 1]);
        var position = 0;
        nint link;
        while (links.Count < MostItems && Pdfium.FPDFLink_Enumerate(page, &position, &link) != 0)
        {
            Pdfium.Rectangle box;
            if (Pdfium.FPDFLink_GetAnnotRect(link, &box) == 0)
                continue;

            var area = PageRect.Between(toShown.Place(box.Left, box.Top), toShown.Place(box.Right, box.Bottom));
            var action = Pdfium.FPDFLink_GetAction(link);
            if (PlaceOf(Pdfium.FPDFLink_GetDest(_document, link), action) is { } to)
                links.Add(new(area, to, Address: null));
            else if (AddressOf(action) is { } address)
                links.Add(new(area, To: null, address));
        }

        AddWrittenOut(page, toShown, links);
        return links.ToImmutable();
    }

    // Addresses that stand on the page as words only, as in most lists of
    // references.
    private static unsafe void AddWrittenOut(
        nint page, Placing toShown, ImmutableArray<PageLink>.Builder links)
    {
        var text = Pdfium.FPDFText_LoadPage(page);
        var written = text == 0 ? 0 : Pdfium.FPDFLink_LoadWebLinks(text);
        try
        {
            var count = written == 0 ? 0 : Pdfium.FPDFLink_CountWebLinks(written);
            var made = links.ToImmutable();
            for (var i = 0; i < count; i++)
            {
                var length = Pdfium.FPDFLink_GetURL(written, i, null, 0);
                var letters = new char[Math.Max(1, length)];
                fixed (char* start = letters)
                    Pdfium.FPDFLink_GetURL(written, i, start, length);
                if (WebAddress.Read(new string(letters).TrimEnd('\0')) is not { } address)
                    continue;

                for (var part = 0; part < Pdfium.FPDFLink_CountRects(written, i); part++)
                {
                    double left, top, right, bottom;
                    if (Pdfium.FPDFLink_GetRect(written, i, part, &left, &top, &right, &bottom) == 0)
                        continue;

                    var area = PageRect.Between(toShown.Place(left, top), toShown.Place(right, bottom));
                    // The paper's own link knows better where it leads.
                    if (!made.Any(link => link.Area.Overlaps(area)))
                        links.Add(new(area, To: null, address));
                }
            }
        }
        finally
        {
            if (written != 0)
                Pdfium.FPDFLink_CloseWebLinks(written);
            if (text != 0)
                Pdfium.FPDFText_ClosePage(text);
        }
    }

    private unsafe Uri? AddressOf(nint action)
    {
        if (action == 0 || Pdfium.FPDFAction_GetType(action).Value != Pdfium.GoesToAddress)
            return null;

        var length = Pdfium.FPDFAction_GetURIPath(_document, action, null, default);
        var bytes = new byte[(int)length.Value];
        fixed (byte* start = bytes)
            Pdfium.FPDFAction_GetURIPath(_document, action, start, length);
        return WebAddress.Read(Encoding.UTF8.GetString(bytes).TrimEnd('\0'));
    }

    // A link has either a place or an action that names one.
    private unsafe PdfPlace? PlaceOf(nint place, nint action)
    {
        if (place == 0 && action != 0 && Pdfium.FPDFAction_GetType(action).Value == Pdfium.GoesToPlace)
            place = Pdfium.FPDFAction_GetDest(_document, action);
        var index = place == 0 ? -1 : Pdfium.FPDFDest_GetDestPageIndex(_document, place);
        if (index < 0 || index >= Pages.Length)
            return null;

        int hasX, hasY, hasZoom;
        float x, y, zoom;
        if (Pdfium.FPDFDest_GetLocationInPage(place, &hasX, &hasY, &hasZoom, &x, &y, &zoom) != 0)
            return new(index + 1, hasX != 0 ? x : 0, hasY != 0 ? y : null);

        CULong count;
        var numbers = stackalloc float[4];
        return Pdfium.FPDFDest_GetView(place, &count, numbers).Value switch
        {
            Pdfium.AtHeight or Pdfium.AtHeightOfText when count.Value >= 1 => new(index + 1, 0, numbers[0]),
            Pdfium.AtRectangle when count.Value >= 4 => new(index + 1, numbers[0], numbers[3]),
            _ => new(index + 1),
        };
    }

    public Task<PagePoint?> LocateAsync(PdfPlace place, CancellationToken cancel = default) =>
        InTurnAsync<PagePoint?>(
            () => place.Y is { } y && Page(place.Page) is var page and not 0
                ? new Placing(page, Pages[place.Page - 1]).Place(place.X, y)
                : null,
            cancel);

    public Task<ImmutableArray<OutlineItem>> ReadOutlineAsync(CancellationToken cancel = default) =>
        InTurnAsync(ReadOutline, cancel);

    private ImmutableArray<OutlineItem> ReadOutline()
    {
        var items = ImmutableArray.CreateBuilder<OutlineItem>();
        var met = new HashSet<nint>();
        Add(parent: 0, depth: 0);
        return items.ToImmutable();

        void Add(nint parent, int depth)
        {
            for (var item = Pdfium.FPDFBookmark_GetFirstChild(_document, parent);
                item != 0 && items.Count < MostItems && met.Add(item);
                item = Pdfium.FPDFBookmark_GetNextSibling(_document, item))
            {
                items.Add(new(
                    TitleOf(item), depth,
                    PlaceOf(Pdfium.FPDFBookmark_GetDest(_document, item), Pdfium.FPDFBookmark_GetAction(item))));
                if (depth < GreatestDepth)
                    Add(item, depth + 1);
            }
        }
    }

    private static unsafe string TitleOf(nint item)
    {
        var length = Pdfium.FPDFBookmark_GetTitle(item, null, default);
        var letters = new char[(int)length.Value / sizeof(char)];
        fixed (char* start = letters)
            Pdfium.FPDFBookmark_GetTitle(item, start, length);

        // In one line, whatever the PDF has in it.
        return string.Join(' ', new string(letters).Split(
            ['\0', '\r', '\n', '\t', ' '], StringSplitOptions.RemoveEmptyEntries));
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
