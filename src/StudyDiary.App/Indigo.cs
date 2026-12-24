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
/// The functions of Indigo that the app uses, by their own names: a library in
/// C++ that knows chemistry. .NET calls this P/Invoke, as in <see cref="Pdfium"/>.
/// Only <see cref="ViewModels.MoleculeReader"/> may call them. Whatever it
/// loads gets a number, and a number below zero means that something failed.
/// </summary>
internal static unsafe partial class Indigo
{
    private const string Library = "indigo";

    // How a bond is drawn: a wedge towards the reader, or a dashed one away.
    public const int Up = 5;
    public const int Down = 6;

    /// <summary>The order of a bond in an aromatic ring that has no double bonds given.</summary>
    public const int Aromatic = 4;

    // Everything Indigo loads belongs to a session, and each thread has its own.
    [LibraryImport(Library)]
    public static partial ulong indigoAllocSessionId();

    [LibraryImport(Library)]
    public static partial void indigoSetSessionId(ulong session);

    [LibraryImport(Library)]
    public static partial int indigoFreeAllObjects();

    // What it returns is Indigo's own, and gone at the next call.
    [LibraryImport(Library)]
    public static partial byte* indigoGetLastError();

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int indigoSetOption(string name, string value);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int indigoLoadMoleculeFromString(string text);

    [LibraryImport(Library)]
    public static partial int indigoAromatize(int molecule);

    [LibraryImport(Library)]
    public static partial int indigoDearomatize(int molecule);

    [LibraryImport(Library)]
    public static partial int indigoLayout(int molecule);

    [LibraryImport(Library)]
    public static partial byte* indigoCheckBadValence(int molecule);

    [LibraryImport(Library)]
    public static partial byte* indigoSmiles(int molecule);

    [LibraryImport(Library)]
    public static partial byte* indigoCanonicalSmiles(int molecule);

    [LibraryImport(Library)]
    public static partial int indigoCountAtoms(int molecule);

    [LibraryImport(Library)]
    public static partial int indigoIterateAtoms(int molecule);

    [LibraryImport(Library)]
    public static partial int indigoIterateBonds(int molecule);

    // 0 after the last one.
    [LibraryImport(Library)]
    public static partial int indigoNext(int iterator);

    [LibraryImport(Library)]
    public static partial int indigoIndex(int item);

    [LibraryImport(Library)]
    public static partial byte* indigoSymbol(int atom);

    // Three numbers: x, y upwards, and z.
    [LibraryImport(Library)]
    public static partial float* indigoXYZ(int atom);

    [LibraryImport(Library)]
    public static partial int indigoGetCharge(int atom, int* charge);

    [LibraryImport(Library)]
    public static partial int indigoGetRadicalElectrons(int atom, int* electrons);

    // 0 for the usual mix.
    [LibraryImport(Library)]
    public static partial int indigoIsotope(int atom);

    [LibraryImport(Library)]
    public static partial int indigoCountImplicitHydrogens(int atom);

    [LibraryImport(Library)]
    public static partial int indigoSource(int bond);

    [LibraryImport(Library)]
    public static partial int indigoDestination(int bond);

    [LibraryImport(Library)]
    public static partial int indigoBondOrder(int bond);

    [LibraryImport(Library)]
    public static partial int indigoBondStereo(int bond);
}
