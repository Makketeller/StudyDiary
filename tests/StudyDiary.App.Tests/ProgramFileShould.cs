// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.Tests;

/// <summary>
/// Real files, small ones that hold what every version of the app holds.
/// </summary>
public sealed class ProgramFileShould : IDisposable
{
    private const string OnlyOnLinux = "Windows lets few users make links, and has no permission to run.";

    private readonly string _folder = Directory.CreateTempSubdirectory("studydiary-tests-").FullName;

    public static bool IsLinux => OperatingSystem.IsLinux();

    private string Program => Path.Combine(_folder, "downloads", "Inse (1)");

    private string Target => Path.Combine(_folder, "programs", "Inse");

    public ProgramFileShould() => WriteInse(Program, "new");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task CopyTheProgramIntoAFolderThatIsNotThereYet()
    {
        await ProgramFile.CopyAsync(Program, Target);

        Assert.Equal(File.ReadAllText(Program), File.ReadAllText(Target));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(Target)!));
    }

    [Fact]
    public async Task ReplaceAnOlderVersion()
    {
        WriteInse(Target, "old");

        await ProgramFile.CopyAsync(Program, Target);

        Assert.Equal(File.ReadAllText(Program), File.ReadAllText(Target));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(Target)!));
    }

    [Fact]
    public async Task LeaveAFileOfTheSameNameThatIsSomethingElse()
    {
        Write(Target, "a shopping list");

        await Assert.ThrowsAsync<IOException>(() => ProgramFile.CopyAsync(Program, Target));

        Assert.Equal("a shopping list", File.ReadAllText(Target));
    }

    [Fact]
    public async Task RefuseAFolderOfTheSameName()
    {
        Directory.CreateDirectory(Target);

        await Assert.ThrowsAsync<IOException>(() => ProgramFile.CopyAsync(Program, Target));

        Assert.True(Directory.Exists(Target));
    }

    [Fact(Skip = OnlyOnLinux, SkipUnless = nameof(IsLinux))]
    public async Task LetTheCopyBeRun()
    {
        await ProgramFile.CopyAsync(Program, Target);

        Assert.True(!OperatingSystem.IsWindows() && File.GetUnixFileMode(Target).HasFlag(UnixFileMode.UserExecute));
    }

    [Fact]
    public async Task DeleteTheFileItWasCopiedFrom()
    {
        await ProgramFile.CopyAsync(Program, Target);

        Assert.True(await ProgramFile.DeleteFormerAsync(Program, Target));

        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(Program)!));
        Assert.True(File.Exists(Target));
    }

    // Whatever the command line says, nothing but a copy of itself goes.
    [Fact]
    public async Task DeleteNoFileThatIsNotTheSameToTheLastByte()
    {
        WriteInse(Target, "old");

        Assert.False(await ProgramFile.DeleteFormerAsync(Program, Target));

        Assert.True(File.Exists(Program));
    }

    [Fact]
    public async Task BeContentWhenTheFileItWasCopiedFromIsGone()
    {
        WriteInse(Target, "new");

        Assert.True(await ProgramFile.DeleteFormerAsync(Path.Combine(_folder, "gone"), Target));
    }

    // It would delete the only copy there is.
    [Fact(Skip = OnlyOnLinux, SkipUnless = nameof(IsLinux))]
    public async Task KeepTheProgramWhenTwoPathsLeadToIt()
    {
        var link = Path.Combine(_folder, "link");
        Directory.CreateSymbolicLink(link, Path.GetDirectoryName(Program)!);
        var sameProgram = Path.Combine(link, Path.GetFileName(Program));

        Assert.True(await ProgramFile.DeleteFormerAsync(Program, sameProgram));

        Assert.True(File.Exists(Program));
        Assert.Single(Directory.GetFiles(link));
    }

    [Fact(Skip = OnlyOnLinux, SkipUnless = nameof(IsLinux))]
    public void FollowEveryLinkInAPath()
    {
        Directory.CreateSymbolicLink(Path.Combine(_folder, "first"), Path.Combine(_folder, "second"));
        Directory.CreateSymbolicLink(Path.Combine(_folder, "second"), Path.GetDirectoryName(Program)!);

        Assert.Equal(
            ProgramFile.RealPath(Program),
            ProgramFile.RealPath(Path.Combine(_folder, "first", Path.GetFileName(Program))));
    }

    // The file is read a megabyte at a time.
    [Theory]
    [InlineData(0)]
    [InlineData((1 << 20) - 5)]
    [InlineData((2 << 20) + 7)]
    public async Task KnowTheAppWhereverItsMarkIs(int start)
    {
        Write(Target, new string(' ', start) + "StudyDiary.Domain" + new string(' ', 100));

        Assert.True(await ProgramFile.IsInseAsync(Target));
    }

    private static void WriteInse(string path, string version) => Write(path, $"StudyDiary.Domain {version}");

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
