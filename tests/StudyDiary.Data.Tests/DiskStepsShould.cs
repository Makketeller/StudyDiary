// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class DiskStepsShould : IDisposable
{
    private readonly string _folder =
        Directory.CreateTempSubdirectory("studydiary-steps-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string PathOf(string name) => Path.Combine(_folder, name);

    [Fact]
    public async Task ReplaceAFileWithAnother()
    {
        await DiskSteps.WriteAsync(PathOf("old"), "old"u8.ToArray());
        await DiskSteps.WriteAsync(PathOf("new"), "new"u8.ToArray());

        await DiskSteps.ReplaceAsync(PathOf("new"), PathOf("old"));

        Assert.Equal("new", File.ReadAllText(PathOf("old")));
        Assert.False(File.Exists(PathOf("new")));
    }

    // A folder in the way fails a rename on every system, as a file held by
    // antivirus does on Windows.
    [Fact]
    public async Task TryAgainWhenSomethingIsBrieflyInTheWay()
    {
        await DiskSteps.WriteAsync(PathOf("new"), "new"u8.ToArray());
        Directory.CreateDirectory(PathOf("old"));

        var replacing = DiskSteps.ReplaceAsync(PathOf("new"), PathOf("old"));
        Assert.False(replacing.IsCompleted);
        Directory.Delete(PathOf("old"));
        await replacing;

        Assert.Equal("new", File.ReadAllText(PathOf("old")));
    }

    [Fact]
    public async Task ReportAFailureThatDoesNotGoAway()
    {
        await DiskSteps.WriteAsync(PathOf("new"), "new"u8.ToArray());
        Directory.CreateDirectory(PathOf("old"));

        var failure = await Record.ExceptionAsync(
            () => DiskSteps.ReplaceAsync(PathOf("new"), PathOf("old")));

        Assert.True(failure is IOException or UnauthorizedAccessException);
        Assert.Equal("new", File.ReadAllText(PathOf("new")));
    }

    [Fact]
    public void NotWaitForAFileThatIsMissing() =>
        Assert.True(DiskSteps.ReplaceAsync(PathOf("missing"), PathOf("old")).IsFaulted);
}
