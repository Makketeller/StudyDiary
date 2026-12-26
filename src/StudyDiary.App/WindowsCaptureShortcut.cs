// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// The shortcut as the shortcut key of a link in the Start menu. Windows looks
/// for such keys there, and starts the program when they are pressed.
/// </summary>
/// <param name="startMenu">The folder of the user's own Start menu.</param>
/// <param name="program">The full path of Inse.</param>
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

    private string NewLinkFile => Path.Combine(startMenu, "Inse quick capture.lnk");

    // From before the app was called Inse.
    private string FormerLinkFile => Path.Combine(startMenu, "StudyDiary quick capture.lnk");

    private string LinkFile => File.Exists(FormerLinkFile) ? FormerLinkFile : NewLinkFile;

    public string? CommandToSetByHand => null;

    public Task<ShortcutKeys?> FindAsync() => TryAsync(() =>
        File.Exists(LinkFile) ? KeysIn(WindowsLink.Read(LinkFile).Keys) : null);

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
        Delete(LinkFile);
        return true;
    });

    public Task FollowProgramAsync() => TryAsync(() =>
    {
        if (!File.Exists(LinkFile))
            return false;

        var link = WindowsLink.Read(LinkFile);
        if (LinkFile == FormerLinkFile || !link.StartsProgram(program))
            Write(link.Keys);
        return true;
    });

    // The link that is there is changed rather than written anew. Windows gives
    // the old keys back only when it sees them go from the link that had them.
    // With a new file in its place, both the old and the new keys would work
    // until the next time someone signs in.
    private void Write(ushort code)
    {
        var link = ReadIfPossible(NewLinkFile) ?? new WindowsLink();
        link.SetProgram(program);
        link.GiveArguments(Program.CaptureArgument);
        link.Describe("Write down a thought in Inse");
        link.Keys = code;
        // Before the new one: Windows gives the same keys to one link only.
        Delete(FormerLinkFile);
        link.Save(NewLinkFile);
    }

    // Without its keys first, for the same reason.
    private static void Delete(string file)
    {
        if (ReadIfPossible(file) is { Keys: not 0 } link)
        {
            link.Keys = 0;
            link.Save(file);
        }

        if (File.Exists(file))
            File.Delete(file);
    }

    // Null for a damaged link too: it has no keys to give back, and must not
    // stand in the way of a new one.
    private static WindowsLink? ReadIfPossible(string file)
    {
        try
        {
            return File.Exists(file) ? WindowsLink.Read(file) : null;
        }
        catch (Exception e) when (e is COMException or IOException)
        {
            return null;
        }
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
}
