// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App;

/// <summary>Where Inse's file is, and moving it (DESIGN §10).</summary>
/// <param name="program">The full path of Inse.</param>
/// <param name="standardFolder">Where it goes unless another folder is chosen.</param>
/// <param name="start">
/// Starts the file given first, and tells it that it came from the second.
/// Throws an <see cref="IOException"/> when it doesn't start.
/// </param>
/// <param name="close">Closes the app the usual way, with its last backup.</param>
internal sealed class ProgramPlace(
    string program, string standardFolder, Version version, AppSettings settings,
    Action<string, string> start, Action close) : IProgramPlace
{
    private static readonly StringComparison AsTheSystemCompares =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    // Once: a file that is deleted or renamed meanwhile was still here.
    private readonly string _realProgram = ProgramFile.RealPath(program);

    public string Program => program;

    public string Version { get; } = version.ToString(fieldCount: 3);

    public string StandardFolder => standardFolder;

    // A stick that is not plugged in is not made up for with an empty folder.
    public string UsualFolder =>
        settings.ProgramFolder is { } chosen && Directory.Exists(chosen) ? chosen : standardFolder;

    // Without settings the app can't know whether it has asked.
    public bool IsToBeOffered =>
        !settings.CouldNotBeRead && !IsIn(UsualFolder) && IsNewerThanTheLastAnswer;

    // An older version than one that was at home is not worth a question.
    private bool IsNewerThanTheLastAnswer =>
        !System.Version.TryParse(settings.VersionLastPlaced, out var last) || last < System.Version.Parse(Version);

    public bool IsIn(string folder) =>
        string.Equals(_realProgram, ProgramFile.RealPath(FileIn(folder)), AsTheSystemCompares);

    public bool IsTakenIn(string folder) => Path.Exists(FileIn(folder));

    public async Task RememberAnswerAsync()
    {
        if (IsNewerThanTheLastAnswer)
            await settings.RememberVersionPlacedAsync(Version);
    }

    /// <summary>
    /// Being in the usual folder is an answer too: an older download that is
    /// opened later must not offer to take this one's place. Nobody asked for
    /// this, so nothing is said when it fails.
    /// </summary>
    public async Task NoticeWhereItIsAsync()
    {
        if (!IsIn(UsualFolder))
            return;

        try
        {
            await RememberAnswerAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    public async Task MoveToAsync(string folder)
    {
        var target = FileIn(folder);
        var wasTaken = IsTakenIn(folder);
        // On another thread: the file is large, and the disk may be slow.
        await Task.Run(() => ProgramFile.CopyAsync(program, target));

        try
        {
            start(target, program);
        }
        catch (IOException) when (!wasTaken)
        {
            // A disk can refuse to start programs. A copy there is of no use.
            File.Delete(target);
            throw;
        }

        // It is there now. If that can't be remembered, it asks once more.
        try
        {
            await settings.SetProgramFolderAsync(
                string.Equals(folder, standardFolder, AsTheSystemCompares) ? null : folder);
            await RememberAnswerAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }

    public void Close() => close();

    private static string FileIn(string folder) => Path.Combine(folder, ProgramFile.Name);
}
