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
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// The shortcut as the shortcut key of a link in the Start menu. Windows looks
/// for such keys there, and starts the program when they are pressed.
/// </summary>
/// <param name="startMenu">The folder of the user's own Start menu.</param>
/// <param name="program">The full path of Fledge.</param>
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsCaptureShortcut(string startMenu, string program)
    : ICaptureShortcut
{
    // The bits a link has for the keys held down, above the key itself.
    private const int LinkShift = 0x100;
    private const int LinkControl = 0x200;
    private const int LinkAlt = 0x400;

    // The virtual-key code of F1, and the others follow it. A letter or a
    // digit is its own code.
    private const int F1 = 0x70;

    private const uint HeldAlt = 0x1;
    private const uint HeldControl = 0x2;
    private const uint HeldShift = 0x4;

    private const int LongestPath = 1024;

    private string NewLinkFile => Path.Combine(startMenu, "Fledge quick capture.lnk");

    // From before the app was called Fledge.
    private string FormerLinkFile => Path.Combine(startMenu, "StudyDiary quick capture.lnk");

    private string LinkFile => File.Exists(FormerLinkFile) ? FormerLinkFile : NewLinkFile;

    public string? CommandToSetByHand => null;

    public Task<ShortcutKeys?> FindAsync() => TryAsync(() =>
        File.Exists(LinkFile) ? KeysIn(ReadLink().GetHotkey()) : null);

    // Windows keeps the keys with its own logo for itself.
    public Task<bool> IsTakenAsync(ShortcutKeys keys) =>
        Task.FromResult(keys.Super || TypesASign(keys) || IsRegistered(keys));

    public Task SetAsync(ShortcutKeys keys) => TryAsync(() =>
    {
        Write(CodeOf(keys));
        return true;
    });

    // Every copy of the app has the same diary on Windows.
    public Task<bool> IsAnotherDiarysAsync() => Task.FromResult(false);

    public Task RemoveAsync() => TryAsync(() =>
    {
        File.Delete(LinkFile);
        return true;
    });

    public Task FollowProgramAsync() => TryAsync(() =>
    {
        if (!File.Exists(LinkFile))
            return false;

        var link = ReadLink();
        var target = new char[LongestPath];
        link.GetPath(target, target.Length, 0, 0);
        if (LinkFile == FormerLinkFile
            || !string.Equals(new string(target).TrimEnd('\0'), program, StringComparison.OrdinalIgnoreCase))
            Write(link.GetHotkey());
        return true;
    });

    private void Write(ushort code)
    {
        var link = NewLink();
        link.SetPath(program);
        link.SetArguments(Program.CaptureArgument);
        link.SetDescription("Write down a thought in Fledge");
        link.SetHotkey(code);
        Directory.CreateDirectory(startMenu);
        // Before the new one: Windows gives the same keys to one link only.
        File.Delete(FormerLinkFile);
        ((IPersistFile)link).Save(NewLinkFile, fRemember: true);
    }

    private IShellLink ReadLink()
    {
        var link = NewLink();
        ((IPersistFile)link).Load(LinkFile, 0);
        return link;
    }

    private static int KeyCode(ShortcutKeys keys) =>
        keys.Key.Length == 1 ? keys.Key[0] : F1 + int.Parse(keys.Key[1..]) - 1;

    private static ushort CodeOf(ShortcutKeys keys) => (ushort)(KeyCode(keys)
        | (keys.Shift ? LinkShift : 0)
        | (keys.Control ? LinkControl : 0)
        | (keys.Alt ? LinkAlt : 0));

    // Null for no keys: the link's Properties can take them away.
    private static ShortcutKeys? KeysIn(ushort code) => (code & 0xFF) switch
    {
        0 => null,
        var key => new ShortcutKeys(
            key is >= F1 and < F1 + 12 ? $"F{key - F1 + 1}" : ((char)key).ToString(),
            Control: (code & LinkControl) != 0,
            Alt: (code & LinkAlt) != 0,
            Shift: (code & LinkShift) != 0),
    };

    // A program that has the keys keeps others from having them, so trying to
    // take them tells.
    private static bool IsRegistered(ShortcutKeys keys)
    {
        const int Trial = 1;
        var held = (keys.Alt ? HeldAlt : 0) | (keys.Control ? HeldControl : 0) | (keys.Shift ? HeldShift : 0);
        if (!RegisterHotKey(0, Trial, held, (uint)KeyCode(keys)))
            return true;

        UnregisterHotKey(0, Trial);
        return false;
    }

    // Ctrl and Alt together are AltGr to Windows, which many keyboards need to
    // type "@", "{" or "€". A shortcut on those keys would take the sign away.
    private static bool TypesASign(ShortcutKeys keys)
    {
        const int Shift = 0x10, Control = 0x11, Alt = 0x12;
        const byte Down = 0x80;
        const uint LeaveTheKeyboardAlone = 0x4;

        if (!keys.Control || !keys.Alt)
            return false;

        var state = new byte[256];
        state[Control] = state[Alt] = Down;
        state[Shift] = keys.Shift ? Down : (byte)0;
        var typed = new ushort[8];
        var count = ToUnicodeEx(
            (uint)KeyCode(keys), 0, state, typed, typed.Length, LeaveTheKeyboardAlone,
            GetKeyboardLayout(0));

        // Below zero is an accent waiting for its letter.
        return count < 0 || (count > 0 && !char.IsControl((char)typed[0]));
    }

    // Everything here is quick, so nothing is awaited. A failure still has to
    // come out of the task, as the interface says.
    private static Task<T> TryAsync<T>(Func<T> action)
    {
        try
        {
            return Task.FromResult(action());
        }
        catch (COMException e)
        {
            return Task.FromException<T>(new IOException(e.Message, e));
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return Task.FromException<T>(e);
        }
    }

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint window, int id, uint held, uint key);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint window, int id);

    [LibraryImport("user32")]
    private static partial nint GetKeyboardLayout(uint thread);

    [LibraryImport("user32")]
    private static partial int ToUnicodeEx(
        uint key, uint scanCode, [In] byte[] state,
        [Out] ushort[] typed, int room,
        uint flags, nint layout);

    // Windows makes and reads links through COM, its way for programs to offer
    // objects to each other. The class is found by its number, and the
    // interface has to list every method in Windows' own order, used or not.

    private static IShellLink NewLink() => (IShellLink)new ShellLink();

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
