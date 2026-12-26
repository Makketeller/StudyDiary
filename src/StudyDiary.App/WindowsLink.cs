// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;

namespace StudyDiary.App;

/// <summary>
/// A link to a program, as in the Start menu. Windows makes and reads them
/// through COM, its way for programs to offer objects to each other. What goes
/// wrong there comes as a <see cref="COMException"/>.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsLink
{
    private const int LongestPath = 1024;

    private readonly IShellLink _link = (IShellLink)new ShellLink();

    public WindowsLink()
    {
    }

    public WindowsLink(string program) => SetProgram(program);

    public static WindowsLink Read(string path)
    {
        var link = new WindowsLink();
        ((IPersistFile)link._link).Load(path, 0);
        return link;
    }

    /// <summary>The keys that start it, in Windows' own code, or 0 for none.</summary>
    public ushort Keys
    {
        get => _link.GetHotkey();
        set => _link.SetHotkey(value);
    }

    public bool StartsProgram(string program)
    {
        var target = new char[LongestPath];
        _link.GetPath(target, target.Length, 0, 0);
        return string.Equals(
            new string(target).TrimEnd('\0'), program, StringComparison.OrdinalIgnoreCase);
    }

    public void SetProgram(string program) => _link.SetPath(program);

    public void GiveArguments(string arguments) => _link.SetArguments(arguments);

    public void Describe(string text) => _link.SetDescription(text);

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        ((IPersistFile)_link).Save(path, fRemember: true);
    }

    // The class is found by its number, and the interface has to list every
    // method in Windows' own order, used or not.

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] file, int room, nint found, uint flags);
        nint GetIDList();
        void SetIDList(nint list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] name, int room);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] folder, int room);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] arguments, int room);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
        ushort GetHotkey();
        void SetHotkey(ushort code);
        int GetShowCmd();
        void SetShowCmd(int show);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] file, int room, out int icon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int icon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(nint window, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
