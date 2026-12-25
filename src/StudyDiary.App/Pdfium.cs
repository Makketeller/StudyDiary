// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.InteropServices;

namespace StudyDiary.App;

/// <summary>
/// The functions of PDFium that the app uses, by their own names. .NET calls
/// this P/Invoke: <c>LibraryImport</c> has the compiler write the step from C#
/// to a library that is not .NET. Only <see cref="PdfiumDocument"/> may call
/// them, one at a time, since PDFium cannot do two things at once.
/// </summary>
internal static unsafe partial class Pdfium
{
    private const string Library = "pdfium";

    public const uint PasswordError = 4;
    public const uint SecurityError = 5;

    // What an action does, and how a place on a page is said.
    public const uint GoesToPlace = 1;
    public const uint GoesToAddress = 3;
    public const uint AtHeight = 3;
    public const uint AtRectangle = 5;
    public const uint AtHeightOfText = 7;

    public const int BgrxFormat = 3;
    public const uint White = 0xFFFFFFFF;

    /// <summary>Also draws what other programs added, such as highlights.</summary>
    public const int WithAnnotations = 0x01;

    [StructLayout(LayoutKind.Sequential)]
    public struct Size
    {
        public float Width;
        public float Height;
    }

    // In the order PDFium has them.
    [StructLayout(LayoutKind.Sequential)]
    public struct Rectangle
    {
        public float Left;
        public float Top;
        public float Right;
        public float Bottom;
    }

    [LibraryImport(Library)]
    public static partial void FPDF_InitLibrary();

    // C's unsigned long is 4 bytes on Windows and 8 on Linux, as CULong is.
    [LibraryImport(Library)]
    public static partial CULong FPDF_GetLastError();

    [LibraryImport(Library)]
    public static partial nint FPDF_LoadMemDocument64(byte* data, nuint size, byte* password);

    [LibraryImport(Library)]
    public static partial void FPDF_CloseDocument(nint document);

    [LibraryImport(Library)]
    public static partial int FPDF_GetPageCount(nint document);

    [LibraryImport(Library)]
    public static partial int FPDF_GetPageSizeByIndexF(nint document, int index, Size* size);

    [LibraryImport(Library)]
    public static partial nint FPDF_LoadPage(nint document, int index);

    [LibraryImport(Library)]
    public static partial void FPDF_ClosePage(nint page);

    [LibraryImport(Library)]
    public static partial int FPDF_PageToDevice(
        nint page, int left, int top, int width, int height, int rotate,
        double pageX, double pageY, int* deviceX, int* deviceY);

    [LibraryImport(Library)]
    public static partial nint FPDFBitmap_CreateEx(int width, int height, int format, nint pixels, int stride);

    [LibraryImport(Library)]
    public static partial int FPDFBitmap_FillRect(nint bitmap, int left, int top, int width, int height, uint colour);

    [LibraryImport(Library)]
    public static partial void FPDFBitmap_Destroy(nint bitmap);

    [LibraryImport(Library)]
    public static partial void FPDF_RenderPageBitmap(
        nint bitmap, nint page, int left, int top, int width, int height, int rotate, int flags);

    [LibraryImport(Library)]
    public static partial nint FPDFText_LoadPage(nint page);

    [LibraryImport(Library)]
    public static partial void FPDFText_ClosePage(nint text);

    [LibraryImport(Library)]
    public static partial int FPDFText_CountChars(nint text);

    [LibraryImport(Library)]
    public static partial uint FPDFText_GetUnicode(nint text, int index);

    [LibraryImport(Library)]
    public static partial int FPDFText_IsHyphen(nint text, int index);

    [LibraryImport(Library)]
    public static partial int FPDFText_GetLooseCharBox(nint text, int index, Rectangle* box);

    [LibraryImport(Library)]
    public static partial int FPDFText_GetCharBox(
        nint text, int index, double* left, double* right, double* bottom, double* top);

    [LibraryImport(Library)]
    public static partial int FPDFText_GetCharOrigin(nint text, int index, double* x, double* y);

    // What is drawn

    public const int IsAPath = 2;

    [LibraryImport(Library)]
    public static partial int FPDFPage_CountObjects(nint page);

    [LibraryImport(Library)]
    public static partial nint FPDFPage_GetObject(nint page, int index);

    [LibraryImport(Library)]
    public static partial int FPDFPageObj_GetType(nint drawn);

    [LibraryImport(Library)]
    public static partial int FPDFPageObj_GetBounds(nint drawn, float* left, float* bottom, float* right, float* top);

    // Fonts, links and the table of contents

    [LibraryImport(Library)]
    public static partial CULong FPDFText_GetFontInfo(nint text, int index, byte* name, CULong length, int* flags);

    [LibraryImport(Library)]
    public static partial nint FPDFText_GetTextObject(nint text, int index);

    [LibraryImport(Library)]
    public static partial nint FPDFTextObj_GetFont(nint textObject);

    [LibraryImport(Library)]
    public static partial int FPDFLink_Enumerate(nint page, int* position, nint* link);

    [LibraryImport(Library)]
    public static partial int FPDFLink_GetAnnotRect(nint link, Rectangle* box);

    [LibraryImport(Library)]
    public static partial nint FPDFLink_GetDest(nint document, nint link);

    [LibraryImport(Library)]
    public static partial nint FPDFLink_GetAction(nint link);

    [LibraryImport(Library)]
    public static partial CULong FPDFAction_GetType(nint action);

    [LibraryImport(Library)]
    public static partial nint FPDFAction_GetDest(nint document, nint action);

    [LibraryImport(Library)]
    public static partial CULong FPDFAction_GetURIPath(nint document, nint action, byte* address, CULong length);

    [LibraryImport(Library)]
    public static partial int FPDFDest_GetDestPageIndex(nint document, nint place);

    [LibraryImport(Library)]
    public static partial int FPDFDest_GetLocationInPage(
        nint place, int* hasX, int* hasY, int* hasZoom, float* x, float* y, float* zoom);

    // Up to four numbers.
    [LibraryImport(Library)]
    public static partial CULong FPDFDest_GetView(nint place, CULong* count, float* numbers);

    [LibraryImport(Library)]
    public static partial nint FPDFLink_LoadWebLinks(nint text);

    [LibraryImport(Library)]
    public static partial void FPDFLink_CloseWebLinks(nint links);

    [LibraryImport(Library)]
    public static partial int FPDFLink_CountWebLinks(nint links);

    [LibraryImport(Library)]
    public static partial int FPDFLink_GetURL(nint links, int index, char* address, int length);

    [LibraryImport(Library)]
    public static partial int FPDFLink_CountRects(nint links, int index);

    [LibraryImport(Library)]
    public static partial int FPDFLink_GetRect(
        nint links, int index, int part, double* left, double* top, double* right, double* bottom);

    // 0 for the first of the top level.
    [LibraryImport(Library)]
    public static partial nint FPDFBookmark_GetFirstChild(nint document, nint item);

    [LibraryImport(Library)]
    public static partial nint FPDFBookmark_GetNextSibling(nint document, nint item);

    // In UTF-16, its length in bytes.
    [LibraryImport(Library)]
    public static partial CULong FPDFBookmark_GetTitle(nint item, char* title, CULong length);

    [LibraryImport(Library)]
    public static partial nint FPDFBookmark_GetDest(nint document, nint item);

    [LibraryImport(Library)]
    public static partial nint FPDFBookmark_GetAction(nint item);
}
