// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// The shortcut as one of GNOME's custom shortcuts, where its Settings show it
/// too. They are reached with <c>gsettings</c>, a program that comes with GNOME.
/// </summary>
/// <param name="gsettings">Runs it with these arguments and gives what it wrote.</param>
/// <param name="program">The full path of Fledge.</param>
/// <param name="dataHome">
/// <c>XDG_DATA_HOME</c>, or null. The desktop may not have it, and a thought
/// must reach the diary that the shortcut was set in.
/// </param>
internal sealed partial class GnomeCaptureShortcut(
    Func<IReadOnlyList<string>, Task<string>> gsettings, string program, string? dataHome)
    : ICaptureShortcut
{
    private const string Shortcuts = "org.gnome.settings-daemon.plugins.media-keys";
    private const string List = "custom-keybindings";
    private const string Path =
        "/org/gnome/settings-daemon/plugins/media-keys/custom-keybindings/studydiary-capture/";

    private const string Name = "Fledge quick capture";

    private const string OtherDataHome = "env XDG_DATA_HOME=";

    // Where GNOME itself keeps keys that work in every program.
    private static readonly string[] KeysOfGnome =
        ["org.gnome.desktop.wm.", "org.gnome.mutter.", "org.gnome.settings-daemon.", "org.gnome.shell."];

    /// <summary>Whether the desktop this runs in keeps its shortcuts as GNOME does.</summary>
    /// <param name="desktop"><c>XDG_CURRENT_DESKTOP</c>, such as "ubuntu:GNOME".</param>
    public static bool IsFor(string? desktop) => desktop?.Split(':').Contains("GNOME") == true;

    public string? CommandToSetByHand => null;

    private string Environment =>
        dataHome is null ? "" : $"{OtherDataHome}{QuotedForShell(dataHome)} ";

    private string Command => $"{Environment}{QuotedForShell(program)} {Program.CaptureArgument}";

    public async Task<ShortcutKeys?> FindAsync() =>
        (await PathsAsync()).Contains(Path) && IsOfThisDiary(await ReadAsync(Path, "command"))
            ? KeysIn(await ReadAsync(Path, "binding"))
            : null;

    public async Task<bool> IsTakenAsync(ShortcutKeys keys)
    {
        foreach (var line in (await gsettings(["list-recursively"])).Split('\n'))
        {
            if (KeysOfGnome.Any(start => line.StartsWith(start, StringComparison.Ordinal))
                && Quoted().Matches(line).Any(quoted => KeysIn(quoted.Groups[1].Value) == keys))
                return true;
        }

        foreach (var path in await PathsAsync())
        {
            if (path != Path && KeysIn(await ReadAsync(path, "binding")) == keys)
                return true;
        }

        return false;
    }

    public async Task<bool> IsAnotherDiarysAsync() =>
        dataHome is not null && (await PathsAsync()).Contains(Path)
        && !IsOfThisDiary(await ReadAsync(Path, "command"));

    public async Task SetAsync(ShortcutKeys keys)
    {
        await WriteAsync("name", Name);
        await WriteAsync("command", Command);
        await WriteAsync("binding", BindingOf(keys));

        // Last, so that GNOME finds it complete.
        var paths = await PathsAsync();
        if (!paths.Contains(Path))
            await WritePathsAsync([.. paths, Path]);

        // gsettings can say that all went well and still have kept nothing.
        if (await FindAsync() != keys)
            throw new IOException("The system didn't keep it.");
    }

    public async Task RemoveAsync()
    {
        await WritePathsAsync((await PathsAsync()).Where(path => path != Path));
        await gsettings(["reset-recursively", SchemaAt(Path)]);
    }

    public async Task FollowProgramAsync()
    {
        if (await FindAsync() is null || await ReadAsync(Path, "command") == Command)
            return;

        // The name too: it was another one before the app was called Fledge.
        await WriteAsync("name", Name);
        await WriteAsync("command", Command);
    }

    // A copy of the diary opened to try something out has another data home,
    // and there is one shortcut for all of them.
    private bool IsOfThisDiary(string command) => dataHome is null
        ? !command.StartsWith(OtherDataHome, StringComparison.Ordinal)
        : command.StartsWith(Environment, StringComparison.Ordinal);

    // GNOME writes keys as "<Control><Alt>n".

    private static string BindingOf(ShortcutKeys keys) =>
        (keys.Super ? "<Super>" : "")
        + (keys.Control ? "<Control>" : "")
        + (keys.Alt ? "<Alt>" : "")
        + (keys.Shift ? "<Shift>" : "")
        + (keys.Key.Length == 1 ? keys.Key.ToLowerInvariant() : keys.Key);

    // Null for no keys, which is how GNOME's Settings turn a shortcut off.
    private static ShortcutKeys? KeysIn(string binding)
    {
        if (Binding().Match(binding) is not { Success: true } match)
            return null;

        var held = match.Groups["held"].Captures
            .Select(capture => capture.Value.ToLowerInvariant()).ToHashSet();
        var key = match.Groups["key"].Value;
        return new ShortcutKeys(
            key.Length == 1 ? key.ToUpperInvariant() : key,
            Control: held.Overlaps(["control", "ctrl", "primary"]),
            Alt: held.Overlaps(["alt", "mod1"]),
            Shift: held.Contains("shift"),
            Super: held.Overlaps(["super", "mod4"]));
    }

    [GeneratedRegex(@"^(<(?<held>\w+)>)*(?<key>\w+)$")]
    private static partial Regex Binding();

    [GeneratedRegex("'([^']*)'")]
    private static partial Regex Quoted();

    // Reading and writing. gsettings writes text the way GLib does: in quotes,
    // with a backslash before a quote or a backslash.

    private async Task<IReadOnlyList<string>> PathsAsync() =>
        [.. Quoted().Matches(await gsettings(["get", Shortcuts, List]))
            .Select(quoted => quoted.Groups[1].Value)];

    private Task WritePathsAsync(IEnumerable<string> paths) =>
        gsettings(["set", Shortcuts, List, $"[{string.Join(", ", paths.Select(path => $"'{path}'"))}]"]);

    private async Task<string> ReadAsync(string path, string key)
    {
        var written = (await gsettings(["get", SchemaAt(path), key])).Trim();
        return written.Length < 2 ? "" : Escaped().Replace(written[1..^1], "$1");
    }

    private Task WriteAsync(string key, string value) =>
        gsettings(["set", SchemaAt(Path), key,
            $"'{value.Replace(@"\", @"\\").Replace("'", @"\'")}'"]);

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex Escaped();

    private static string SchemaAt(string path) => $"{Shortcuts}.custom-keybinding:{path}";

    private static string QuotedForShell(string text) => $"'{text.Replace("'", @"'\''")}'";

    /// <summary>The real <c>gsettings</c>.</summary>
    public static async Task<string> RunGsettingsAsync(IReadOnlyList<string> arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("gsettings", arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            }) ?? throw new IOException("gsettings didn't start.");

            // Both at once: a program stops when nobody empties what it writes.
            var output = process.StandardOutput.ReadToEndAsync();
            var problem = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            return process.ExitCode == 0
                ? await output
                : throw new IOException((await problem).Trim());
        }
        catch (Win32Exception e)
        {
            // What .NET throws on every system for a program that isn't there.
            throw new IOException(e.Message, e);
        }
    }
}
