// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace StudyDiary.App;

/// <summary>The entry as a link in the Start menu.</summary>
/// <param name="startMenu">The folder of the user's own Start menu.</param>
/// <param name="program">The full path of Fledge, whose logo the link shows.</param>
[SupportedOSPlatform("windows")]
internal sealed class WindowsAppMenuEntry(string startMenu, string program) : IAppMenuEntry
{
    public string MenuName => "Start menu";

    public bool Exists => File.Exists(LinkFile);

    public bool IsRight => Try(() => WindowsLink.Read(LinkFile).StartsProgram(program));

    private string LinkFile => Path.Combine(startMenu, "Fledge.lnk");

    public void Write() => Try(() =>
    {
        var link = new WindowsLink(program);
        link.Describe("Write down what you learn, and remember it");
        link.Save(LinkFile);
        return true;
    });

    public void Remove()
    {
        if (Exists)
            File.Delete(LinkFile);
    }

    private static T Try<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (COMException e)
        {
            throw new IOException(e.Message, e);
        }
    }
}
