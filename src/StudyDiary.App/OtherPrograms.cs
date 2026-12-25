// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace StudyDiary.App;

/// <summary>
/// Opens a link, a file or a folder in the program the system has for it.
/// </summary>
/// <remarks>
/// On Linux, Avalonia 12.1.0 hands the address to a shell as one line of text.
/// The shell fills in names such as $HOME, and what is done against its other
/// signs breaks addresses with an &amp; or a bracket. A program started without
/// a shell gets the address exactly as it is.
/// </remarks>
internal static class OtherPrograms
{
    public static Task<bool> OpenAsync(TopLevel window, Uri address) => OperatingSystem.IsLinux()
        ? StartAsync(address.AbsoluteUri)
        : window.Launcher.LaunchUriAsync(address);

    public static Task<bool> OpenAsync(TopLevel window, DirectoryInfo folder) => OperatingSystem.IsLinux()
        ? StartAsync(folder.FullName)
        : window.Launcher.LaunchDirectoryInfoAsync(folder);

    public static Task<bool> OpenAsync(TopLevel window, FileInfo file) => OperatingSystem.IsLinux()
        ? StartAsync(file.FullName)
        : window.Launcher.LaunchFileInfoAsync(file);

    // The list of arguments is given to the program as a list, never as text
    // that has to be taken apart again.
    internal static ProcessStartInfo OpenerOf(string target) => new("xdg-open", [target]);

    private static async Task<bool> StartAsync(string target)
    {
        try
        {
            // Not waited for: some browsers run until they are closed.
            using var opener = await Task.Run(() => Process.Start(OpenerOf(target)));
            return opener is not null;
        }
        catch (Win32Exception)
        {
            // What .NET throws on every system for a program that isn't there.
            return false;
        }
    }
}
