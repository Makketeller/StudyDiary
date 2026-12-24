// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Security.Cryptography;
using System.Text;

namespace StudyDiary.App;

/// <summary>
/// The entry as a desktop entry in the user's own data folder, where every
/// Linux desktop looks for apps
/// (https://specifications.freedesktop.org/desktop-entry-spec/latest/).
/// </summary>
/// <param name="program">The full path of Fledge.</param>
/// <param name="logo">Opens the logo, a PNG of 256 by 256.</param>
/// <param name="userData">The usual data folder, <c>~/.local/share</c>.</param>
/// <param name="dataHome">
/// <c>XDG_DATA_HOME</c>, or null. The entry must open the diary that it was
/// made from, and the desktop may not have it.
/// </param>
internal sealed class LinuxAppMenuEntry(string program, Func<Stream> logo, string userData, string? dataHome)
    : IAppMenuEntry
{
    // The name from before the app was called Fledge. It stays: people made the
    // file by hand until 0.21.0, and a second one would be a second Fledge.
    private const string FileName = "studydiary";

    public string MenuName => "app menu";

    public bool Exists => File.Exists(EntryFile);

    public bool IsRight =>
        File.Exists(LogoFile) && File.ReadLines(EntryFile).Contains(StartLine);

    // A data folder that was named for one start has no menu of its own.
    private string Folder => dataHome is not null && Directory.Exists(Path.Combine(dataHome, "applications"))
        ? dataHome
        : userData;

    // Every diary has an entry of its own.
    private string Id => dataHome is null
        ? FileName
        : $"{FileName}-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(dataHome)))[..8]}";

    private string EntryFile => Path.Combine(Folder, "applications", $"{Id}.desktop");

    private string LogoFile =>
        Path.Combine(Folder, "icons", "hicolor", "256x256", "apps", $"{Id}.png");

    private string StartLine => $"Exec={Command()}";

    public void Write()
    {
        // The logo first, so that the menu finds it with the entry.
        WriteWhole(LogoFile, file =>
        {
            using var picture = logo();
            picture.CopyTo(file);
        });
        WriteWhole(EntryFile, file => file.Write(Encoding.UTF8.GetBytes(Text())));
    }

    public void Remove()
    {
        if (Exists)
            File.Delete(EntryFile);
        if (File.Exists(LogoFile))
            File.Delete(LogoFile);
    }

    // StartupWMClass is what Avalonia calls its windows. By it the desktop knows
    // that they belong to this entry, and gives them its logo.
    private string Text() => $"""
        [Desktop Entry]
        Type=Application
        Name=Fledge
        GenericName=Study diary
        Comment=Write down what you learn, and remember it
        {StartLine}
        TryExec={Escaped(program)}
        Icon={Escaped(LogoFile)}
        Terminal=false
        Categories=Education;
        StartupWMClass=Fledge
        Actions=capture;

        [Desktop Action capture]
        Name=Quick capture
        Exec={Command(Program.CaptureArgument)}

        """.ReplaceLineEndings("\n");

    private string Command(params IEnumerable<string> arguments)
    {
        IEnumerable<string> start = dataHome is null ? [program] : ["env", $"XDG_DATA_HOME={dataHome}", program];
        return string.Join(' ', start.Concat(arguments).Select(InCommand));
    }

    // Twice over: a command has quotes with a backslash before four signs, and
    // is itself a value, where a backslash is written as two.
    private static string InCommand(string argument)
    {
        var quoted = new StringBuilder("\"");
        foreach (var sign in argument)
        {
            if (sign is '"' or '`' or '$' or '\\')
                quoted.Append('\\');
            quoted.Append(sign == '%' ? "%%" : sign.ToString());
        }

        return Escaped(quoted.Append('"').ToString());
    }

    private static string Escaped(string value) => value
        .Replace(@"\", @"\\").Replace("\n", @"\n").Replace("\r", @"\r").Replace("\t", @"\t");

    // Through a second file, so that the desktop never reads half of one.
    private static void WriteWhole(string path, Action<Stream> write)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var unfinished = path + ".tmp";
        using (var file = File.Create(unfinished))
            write(file);
        File.Move(unfinished, path, overwrite: true);
    }
}
