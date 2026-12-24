// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.Tests;

public sealed class LinuxAppMenuEntryShould : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("studydiary-tests-").FullName;

    private string UserData => Path.Combine(_folder, "share");

    private string Applications => Path.Combine(UserData, "applications");

    private string EntryFile => Path.Combine(Applications, "studydiary.desktop");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void WriteAnEntryWithTheLogoForTheProgram()
    {
        var entry = AnEntry("/home/mb/Downloads/Fledge");
        Assert.False(entry.Exists);

        entry.Write();

        Assert.True(entry.Exists);
        Assert.True(entry.IsRight);
        var lines = File.ReadAllLines(EntryFile);
        Assert.Contains("Name=Fledge", lines);
        Assert.Contains("Exec=\"/home/mb/Downloads/Fledge\"", lines);
        Assert.Contains("Exec=\"/home/mb/Downloads/Fledge\" \"--capture\"", lines);
        var logo = Assert.Single(lines, line => line.StartsWith("Icon=", StringComparison.Ordinal))["Icon=".Length..];
        // An entry has two backslashes for one.
        Assert.Equal("logo", File.ReadAllText(logo.Replace(@"\\", @"\")));
    }

    [Fact]
    public void LeaveNothingBehindWhenRemoved()
    {
        var entry = AnEntry();
        entry.Write();

        entry.Remove();
        entry.Remove();

        Assert.False(entry.Exists);
        Assert.Empty(Directory.GetFiles(_folder, "*", SearchOption.AllDirectories));
    }

    // People made one by hand from the file that came with the app until 0.21.0.
    [Fact]
    public void TakeOverAnEntryMadeByHand()
    {
        Directory.CreateDirectory(Applications);
        File.WriteAllText(EntryFile, "[Desktop Entry]\nName=StudyDiary\nExec=/home/mb/Applications/StudyDiary\n");
        var entry = AnEntry();
        Assert.True(entry.Exists);
        Assert.False(entry.IsRight);

        entry.Write();

        Assert.True(entry.IsRight);
        Assert.Equal([EntryFile], Directory.GetFiles(Applications));
    }

    [Fact]
    public void KnowThatTheProgramHasMovedOrTheLogoIsGone()
    {
        AnEntry("/old/Fledge").Write();
        Assert.False(AnEntry("/new/Fledge").IsRight);

        foreach (var logo in Directory.GetFiles(UserData, "*.png", SearchOption.AllDirectories))
            File.Delete(logo);
        Assert.False(AnEntry("/old/Fledge").IsRight);
    }

    [Theory]
    [InlineData("/my apps/Fledge", "\"/my apps/Fledge\"")]
    [InlineData("/100%/Fledge", "\"/100%%/Fledge\"")]
    [InlineData(@"/$a`b""c/Fledge", @"""/\\$a\\`b\\""c/Fledge""")]
    [InlineData(@"/a\b/Fledge", @"""/a\\\\b/Fledge""")]
    public void WriteAnyPathSoThatTheDesktopReadsItBack(string program, string expected)
    {
        AnEntry(program).Write();

        Assert.Contains($"Exec={expected}", File.ReadAllLines(EntryFile));
    }

    [Fact]
    public void GiveADiaryWithADataFolderOfItsOwnAnEntryOfItsOwn()
    {
        AnEntry().Write();
        var other = AnEntry(dataHome: "/tmp/try fledge");
        Assert.False(other.Exists);

        other.Write();

        Assert.Equal(2, Directory.GetFiles(Applications).Length);
        var file = Assert.Single(Directory.GetFiles(Applications), file => file != EntryFile);
        Assert.Contains(
            "Exec=\"env\" \"XDG_DATA_HOME=/tmp/try fledge\" \"/apps/Fledge\"", File.ReadAllLines(file));

        other.Remove();
        Assert.True(AnEntry().IsRight);
    }

    [Fact]
    public void UseTheDataFolderWhereTheDesktopLooksWhenThatIsAnotherOne()
    {
        var dataHome = Path.Combine(_folder, "data");
        Directory.CreateDirectory(Path.Combine(dataHome, "applications"));

        AnEntry(dataHome: dataHome).Write();

        Assert.Single(Directory.GetFiles(Path.Combine(dataHome, "applications")));
        Assert.False(Directory.Exists(UserData));
    }

    private LinuxAppMenuEntry AnEntry(string program = "/apps/Fledge", string? dataHome = null) =>
        new(program, () => new MemoryStream("logo"u8.ToArray()), UserData, dataHome);
}
