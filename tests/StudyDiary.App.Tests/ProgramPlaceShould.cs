// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.Tests;

public sealed class ProgramPlaceShould : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("studydiary-tests-").FullName;

    private readonly List<string> _started = [];
    private bool _startFails;

    public ProgramPlaceShould()
    {
        Write(InDownloads, "new");
        Directory.CreateDirectory(Profile);
    }

    private string InDownloads => Path.Combine(_folder, "downloads", "Inse");

    private string Standard => Path.Combine(_folder, "programs");

    private string AtHome => Path.Combine(Standard, ProgramFile.Name);

    // Two above, as in studydiary/profiles/default.
    private string Profile => Path.Combine(_folder, "data", "profiles", "default");

    private string SettingsFile => Path.Combine(_folder, "data", "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task AskOnceForEachVersion()
    {
        var place = await APlace();
        Assert.True(place.IsToBeOffered);

        await place.RememberAnswerAsync();

        Assert.False((await APlace()).IsToBeOffered);
        Assert.True((await APlace(version: "1.1.1")).IsToBeOffered);
        Assert.True((await APlace(version: "1.10.0")).IsToBeOffered);
    }

    [Fact]
    public async Task NotAskAtHome()
    {
        Write(AtHome, "new");

        Assert.False((await APlace(AtHome)).IsToBeOffered);
    }

    // It opened from the right place, so a download of last month must not
    // offer to take its place.
    [Fact]
    public async Task NotOfferToReplaceANewerVersionThatWasAtHome()
    {
        Write(AtHome, "newest");
        await (await APlace(AtHome, version: "1.2.0")).NoticeWhereItIsAsync();

        Assert.False((await APlace(version: "1.1.0")).IsToBeOffered);
        Assert.True((await APlace(version: "1.3.0")).IsToBeOffered);
    }

    [Fact]
    public async Task NotTakeBeingElsewhereForAnAnswer()
    {
        await (await APlace()).NoticeWhereItIsAsync();

        Assert.True((await APlace()).IsToBeOffered);
    }

    // It can't know whether it has asked.
    [Fact]
    public async Task NotAskWhileTheSettingsCannotBeRead()
    {
        Write(SettingsFile, "not json");

        Assert.False((await APlace()).IsToBeOffered);
    }

    [Fact]
    public async Task CopyItselfAndStartTheCopy()
    {
        await (await APlace()).MoveToAsync(Standard);

        Assert.True(File.Exists(AtHome));
        Assert.Equal([AtHome, InDownloads], _started);
    }

    [Fact]
    public async Task ComeBackToAChosenFolderWithTheNextVersion()
    {
        var chosen = Directory.CreateDirectory(Path.Combine(_folder, "mine")).FullName;
        await (await APlace()).MoveToAsync(chosen);

        var next = await APlace(version: "1.2.0");

        Assert.Equal(chosen, next.UsualFolder);
        Assert.True(next.IsToBeOffered);
        Assert.True(next.IsTakenIn(chosen));
        Assert.False((await APlace(Path.Combine(chosen, ProgramFile.Name), "1.2.0")).IsToBeOffered);
    }

    [Fact]
    public async Task ForgetAChosenFolderOnceItIsBackInTheStandardOne()
    {
        await (await APlace()).MoveToAsync(Directory.CreateDirectory(Path.Combine(_folder, "mine")).FullName);

        await (await APlace()).MoveToAsync(Standard);

        Assert.Equal(Standard, (await APlace()).UsualFolder);
    }

    // On a stick that is not plugged in.
    [Fact]
    public async Task UseTheStandardFolderWhileTheChosenOneIsMissing()
    {
        var chosen = Directory.CreateDirectory(Path.Combine(_folder, "stick")).FullName;
        await (await APlace()).MoveToAsync(chosen);
        Directory.Delete(chosen, recursive: true);

        Assert.Equal(Standard, (await APlace()).UsualFolder);
    }

    // Some disks refuse to start programs.
    [Fact]
    public async Task ChangeNothingWhenTheCopyDoesNotStart()
    {
        _startFails = true;

        await Assert.ThrowsAsync<IOException>(async () => await (await APlace()).MoveToAsync(Standard));

        Assert.False(File.Exists(AtHome));
        Assert.True(File.Exists(InDownloads));
        Assert.True((await APlace()).IsToBeOffered);
    }

    private async Task<ProgramPlace> APlace(string? program = null, string version = "1.1.0") => new(
        program ?? InDownloads, Standard, new Version($"{version}.0"), await AppSettings.LoadAsync(Profile),
        Start, close: () => { });

    private void Start(string program, string from)
    {
        if (_startFails)
            throw new IOException("Permission denied");

        _started.AddRange([program, from]);
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"StudyDiary.Domain {text}");
    }
}
