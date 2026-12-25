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

/// <summary>
/// Reads real files with the real engine. This is also what shows that the
/// engine is there and works on each system the tests run on.
/// </summary>
public sealed class PdfiumDocumentShould : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"studydiary-{Guid.NewGuid():N}.pdf");

    public void Dispose() => File.Delete(_file);

    private async Task<PdfOpening> OpenAsync(byte[] content)
    {
        await File.WriteAllBytesAsync(_file, content, TestContext.Current.CancellationToken);
        return await PdfiumDocument.OpenAsync(_file);
    }

    private async Task<IPdfDocument> ADocument(params SmallPdf.Page[] pages) =>
        Assert.IsType<PdfOpening.Opened>(await OpenAsync(SmallPdf.Write(pages))).Document;

    private static Task<PageText> ReadAsync(IPdfDocument document, int page = 1) =>
        document.ReadTextAsync(page, TestContext.Current.CancellationToken);

    // A black square of 100 points, 50 from the left and the top.
    private static readonly SmallPdf.Page ASquare = new("50 250 100 100 re f");

    [Fact]
    public async Task ReadTheTextOfAPageAndWhereItIs()
    {
        using var document = await ADocument(
            SmallPdf.Text("The edge of a film carries a", "current that lasts."), SmallPdf.Text("Two"));

        Assert.Equal([new PageSize(300, 400), new PageSize(300, 400)], document.Pages);
        var text = await ReadAsync(document);
        var found = Assert.Single(text.Find("current"));
        var place = Assert.Single(text.PlacesOf(found));
        Assert.Equal(50, place.Left, tolerance: 1);
        Assert.InRange(place.CentreY, 60, 72);
        Assert.Equal(
            "The edge of a film carries a current that lasts.",
            text.Read(text.ParagraphAt(text.LetterAt(new(60, place.CentreY))!.Value)));
        Assert.Single((await ReadAsync(document, page: 2)).Find("two"));
    }

    // The sign of a root is a letter, and its bar a line drawn beside it.
    [Fact]
    public async Task SeeHowFarARootReaches()
    {
        const string Table = "1 begincodespacerange <00> <FF> endcodespacerange\n1 beginbfchar <56> <221A> endbfchar";
        var page = new SmallPdf.Page(
            "BT /A 10 Tf 50 342 Td (V) Tj ET BT /F 10 Tf 56.7 342 Td (a+b is) Tj ET 56.7 349 17 0.4 re f",
            "/Resources << /Font << /F 3 0 R /A << /Type /Font /Subtype /Type1 /BaseFont /Helvetica /ToUnicode 6 0 R >> >> >>");
        using var document = Assert.IsType<PdfOpening.Opened>(await OpenAsync(SmallPdf.Write(
            [page], "", $"<< /Length {Table.Length} >>\nstream\n{Table}\nendstream"))).Document;

        var text = await ReadAsync(document);
        Assert.Equal("√(a+b) is", text.Read(text.ParagraphAt(0)));
    }

    // As Firefox saves one: fonts without a name, with a table of what each
    // sign is, and in it the same sign for "fi" in one and "fl" in the other.
    [Fact]
    public async Task ReadTheJoinedLettersOfTwoFontsInABrowsersPdf()
    {
        const string Table = "1 begincodespacerange <00> <FF> endcodespacerange\n1 beginbfchar <41> <E000> endbfchar";
        const string Font = "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /ToUnicode 6 0 R >>";
        var page = new SmallPdf.Page(
            "BT /A 10 Tf 50 342 Td (Arst) Tj ET BT /B 10 Tf 100 342 Td (Aux) Tj ET",
            $"/Resources << /Font << /A {Font} /B {Font} >> >>");
        using var document = Assert.IsType<PdfOpening.Opened>(await OpenAsync(SmallPdf.Write(
            [page], "", $"<< /Length {Table.Length} >>\nstream\n{Table}\nendstream"))).Document;

        Assert.Equal("first flux", (await ReadAsync(document)).Words.Trim());
    }

    [Fact]
    public async Task MakeAWordWholeThatThePageBreaks()
    {
        using var document = await ADocument(SmallPdf.Text("The edge of a film carries a cur-", "rent that lasts."));

        var text = await ReadAsync(document);

        Assert.Single(text.Find("current that"));
    }

    [Theory]
    [InlineData("/Rotate 90", 400, 300)]
    [InlineData("/CropBox [20 20 280 380]", 260, 360)]
    public async Task PlaceTheTextOfATurnedOrCutPageWhereItIsShown(string more, double width, double height)
    {
        using var document = await ADocument(SmallPdf.Text("Text") with { more = more });

        var text = await ReadAsync(document);

        Assert.Equal(new PageSize(width, height), document.Pages[0]);
        var area = text.AreaOf(text.Find("Text").Single())!.Value;
        var expected = more.StartsWith("/Rotate", StringComparison.Ordinal)
            ? new PagePoint(400 - 54, 60) // what was at the top is at the right
            : new PagePoint(40, 34);
        Assert.True(area.Grow(4).Contains(expected), $"{expected} is not in {area}.");
    }

    [Fact]
    public async Task DrawAPartOfAPage()
    {
        using var document = await ADocument(ASquare);
        using var bitmap = new SKBitmap(new SKImageInfo(100, 100, SKColorType.Bgra8888, SKAlphaType.Opaque));

        // The corner of the square is in the middle of this part.
        await document.DrawAsync(
            1, new PageRect(25, 25, 75, 75), new Pixels(bitmap.GetPixels(), 100, 100, bitmap.RowBytes),
            TestContext.Current.CancellationToken);

        Assert.Equal(SKColors.White, bitmap.GetPixel(40, 40));
        Assert.Equal(SKColors.White, bitmap.GetPixel(60, 40));
        Assert.Equal(SKColors.Black, bitmap.GetPixel(60, 60));
    }

    [Fact]
    public async Task CutOutASharpPictureThatKnowsItsSize()
    {
        using var document = await ADocument(ASquare);

        var png = await document.CutOutAsync(
            [new(1, new PageRect(40, 40, 160, 100))], TestContext.Current.CancellationToken);

        using var picture = SKBitmap.Decode(png);
        Assert.Equal((600, 300), (picture.Width, picture.Height));
        Assert.Equal(SKColors.White, picture.GetPixel(20, 20));
        Assert.Equal(SKColors.Black, picture.GetPixel(300, 200));
        // 120 points are 160 units on a screen, and it is shown a quarter larger.
        Assert.Equal(200, PngPicture.WidthOf(png)!.Value, tolerance: 0.1);
    }

    [Fact]
    public async Task PutThePartsOfAPictureUnderEachOther()
    {
        using var document = await ADocument(ASquare, ASquare);

        var png = await document.CutOutAsync(
            [new(1, new PageRect(40, 40, 160, 100)), new(2, new PageRect(60, 60, 100, 80))],
            TestContext.Current.CancellationToken);

        using var picture = SKBitmap.Decode(png);
        Assert.Equal((600, 400), (picture.Width, picture.Height));
        Assert.Equal(SKColors.White, picture.GetPixel(20, 20));
        Assert.Equal(SKColors.Black, picture.GetPixel(100, 350));
        Assert.Equal(SKColors.White, picture.GetPixel(300, 350)); // beside the narrower one
    }

    // Links and contents

    private static string Link(string where, string to) =>
        $"<< /Type /Annot /Subtype /Link /Rect [{where}] {to} >>";

    [Fact]
    public async Task ReadWhereTheLinksOfAPageLead()
    {
        var second = SmallPdf.NumberOf(2);
        using var document = await ADocument(
            SmallPdf.Text("A page") with
            {
                more = "/Annots ["
                    + Link("50 300 80 310", $"/Dest [{second} 0 R /XYZ 40 380 null]")
                    + Link("50 280 80 290", $"/A << /S /GoTo /D [{second} 0 R /FitH 200] >>")
                    + Link("50 260 80 270", $"/Dest [{second} 0 R /Fit]")
                    + Link("50 240 80 250", "/A << /S /URI /URI (https://example.org/a) >>")
                    + Link("50 220 80 230", "/A << /S /URI /URI (file:///etc/passwd) >>")
                    + Link("50 200 80 210", "/A << /S /Launch /F (run.exe) >>")
                    + "]",
            },
            SmallPdf.Text("Two"));

        var links = await document.ReadLinksAsync(1, TestContext.Current.CancellationToken);

        // The last two would open a file or start a program.
        Assert.Equal(
            [
                new PdfPlace(2, 40, 380), new PdfPlace(2, 0, 200), new PdfPlace(2), null,
            ],
            links.Select(link => link.To));
        Assert.Equal("https://example.org/a", links[3].Address?.ToString());
        Assert.True(links[0].Area.Contains(new PagePoint(60, 95)));
        Assert.Equal(
            new PagePoint(40, 20), await document.LocateAsync(links[0].To!, TestContext.Current.CancellationToken));
        Assert.Null(await document.LocateAsync(links[2].To!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MakeALinkOfAnAddressThatIsOnlyWrittenOut()
    {
        using var document = await ADocument(SmallPdf.Text("See https://example.org/data for more."));

        var link = Assert.Single(await document.ReadLinksAsync(1, TestContext.Current.CancellationToken));

        Assert.Equal("https://example.org/data", link.Address?.ToString());
        Assert.InRange(link.Area.Left, 65, 80);
        Assert.InRange(link.Area.CentreY, 50, 62);
    }

    [Fact]
    public async Task ReadTheTableOfContents()
    {
        // Objects 8 to 11 come after two pages.
        var pdf = SmallPdf.Write(
            [SmallPdf.Text("One"), SmallPdf.Text("Two")], "/Outlines 8 0 R",
            "<< /First 9 0 R /Last 11 0 R >>",
            $"<< /Title (Methods) /Parent 8 0 R /Next 11 0 R /First 10 0 R /Last 10 0 R /Dest [{SmallPdf.NumberOf(1)} 0 R /XYZ 0 300 null] >>",
            $"<< /Title <FEFF004B00FC0068006C0065006E> /Parent 9 0 R /Dest [{SmallPdf.NumberOf(2)} 0 R /Fit] >>",
            // Its next one is the first: a broken PDF can go round in circles.
            "<< /Title (Nowhere) /Parent 8 0 R /Next 9 0 R >>");
        using var document = Assert.IsType<PdfOpening.Opened>(await OpenAsync(pdf)).Document;

        Assert.Equal(
            [
                new OutlineItem("Methods", 0, new PdfPlace(1, 0, 300)),
                new OutlineItem("Kühlen", 1, new PdfPlace(2)),
                new OutlineItem("Nowhere", 0, null),
            ],
            await document.ReadOutlineAsync(TestContext.Current.CancellationToken));
    }

    // A password

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong")]
    public async Task StayLockedWithoutTheRightPassword(string? password)
    {
        await File.WriteAllBytesAsync(_file, LockedPdf.Content, TestContext.Current.CancellationToken);

        Assert.IsType<PdfOpening.Locked>(await PdfiumDocument.OpenAsync(_file, password));
    }

    [Fact]
    public async Task OpenWithItsPassword()
    {
        await File.WriteAllBytesAsync(_file, LockedPdf.Content, TestContext.Current.CancellationToken);

        using var document = Assert.IsType<PdfOpening.Opened>(
            await PdfiumDocument.OpenAsync(_file, LockedPdf.Password)).Document;

        Assert.Single((await ReadAsync(document)).Find("Behind the lock"));
    }

    [Fact]
    public async Task FindNoTextOnAPageThatIsAPicture()
    {
        using var document = await ADocument(ASquare);

        Assert.False((await ReadAsync(document)).HasText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no PDF at all")]
    [InlineData("%PDF-1.4\n% and nothing more")]
    public async Task RefuseWhatIsNoPdf(string content)
    {
        var refused = Assert.IsType<PdfOpening.Refused>(await OpenAsync(System.Text.Encoding.ASCII.GetBytes(content)));

        Assert.Equal("It is damaged, or no PDF.", refused.Reason);
    }

    // The file is read whole when it opens: a backup, or someone who replaces
    // it, never waits for the paper to be closed.
    [Fact]
    public async Task LeaveTheFileFreeWhileItIsRead()
    {
        using var document = await ADocument(SmallPdf.Text("One"), SmallPdf.Text("Two"));

        File.Delete(_file);

        Assert.Single((await ReadAsync(document, page: 2)).Find("Two"));
    }

    [Fact]
    public async Task GiveUpWhatIsAskedOfAClosedDocument()
    {
        var document = await ADocument(SmallPdf.Text("One"));

        document.Dispose();
        document.Dispose();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadAsync(document));
    }

    // The engine does one thing at a time, and its documents are read from
    // many threads at once.
    [Fact]
    public async Task KeepPagesApartWhenManyAreAskedForAtOnce()
    {
        using var document = await ADocument([.. Enumerable.Range(1, 30).Select(i => SmallPdf.Text($"Page {i}."))]);

        var texts = await Task.WhenAll(Enumerable.Range(1, 30).Select(page => ReadAsync(document, page)));

        Assert.All(texts, (text, i) => Assert.Single(text.Find($"Page {i + 1}.")));
    }

    [Fact]
    public void KnowWhereTheEngineIs() => Assert.True(
        NativeLibrary.TryLoad("pdfium", typeof(PdfiumDocument).Assembly, searchPath: null, out _));
}
