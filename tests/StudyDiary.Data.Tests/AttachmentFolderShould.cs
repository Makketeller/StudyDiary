// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class AttachmentFolderShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private AttachmentFolder Attachments => new(_profile.Folder);

    [Fact]
    public async Task GiveBackWhatItWasGiven()
    {
        // Longer than the part that says what kind of image it is.
        var image = TestProfile.AnImage(new string('x', 100_000));

        var name = await Attachments.AddAsync(new MemoryStream(image));

        await using var kept = Attachments.Open(name!);
        var bytes = new MemoryStream();
        await kept!.CopyToAsync(bytes, TestContext.Current.CancellationToken);
        Assert.Equal(image, bytes.ToArray());
    }

    public static TheoryData<byte[], string> Kinds() => new()
    {
        { TestProfile.AnImage(), ".png" },
        { [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0, 0], ".jpg" },
        { [.. "GIF89a and the rest"u8], ".gif" },
        { [.. "RIFF1234WEBPVP8 "u8], ".webp" },
        { [.. "BM and the rest"u8], ".bmp" },
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task NameAnImageByWhatIsInIt(byte[] image, string extension)
    {
        var name = await Attachments.AddAsync(new MemoryStream(image));

        Assert.True(AttachmentName.IsOne(name));
        Assert.EndsWith(extension, name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("%PDF-1.7 and the rest")]
    [InlineData("RIFF1234WAVEfmt ")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'>")]
    public async Task KeepNothingThatIsNoImage(string content)
    {
        Assert.Null(await Attachments.AddAsync(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content))));

        Assert.False(Directory.Exists(Path.Combine(_profile.Folder, "attachments")));
    }

    [Fact]
    public async Task KeepTheSameImageTwiceAsTwoFiles()
    {
        var first = await _profile.AddImageAsync();
        var second = await _profile.AddImageAsync();

        Assert.NotEqual(first, second);
        Assert.Equal(2, Directory.GetFiles(Path.Combine(_profile.Folder, "attachments")).Length);
    }

    [Fact]
    public async Task FindAFileAgainOnceItIsPutBack()
    {
        var name = await _profile.AddImageAsync();
        var elsewhere = Path.Combine(_profile.Chosen, name);
        File.Move(_profile.AttachmentPath(name), elsewhere);
        Assert.Null(Attachments.Open(name));

        File.Move(elsewhere, _profile.AttachmentPath(name));

        await using var found = Attachments.Open(name);
        Assert.NotNull(found);
    }

    [Theory]
    [InlineData("../payload.json")]
    [InlineData("/etc/passwd")]
    [InlineData("../a3f2c9d1b07e.png")]
    [InlineData("plot.png")]
    public void RefuseToLookForAnythingElse(string name) =>
        Assert.Throws<ArgumentException>(() => Attachments.Open(name));

    [Fact]
    public async Task KeepAnImageWhenItsEntryIsDeleted()
    {
        var store = await _profile.CreateAsync();
        var name = await _profile.AddImageAsync();
        var entry = TestProfile.AnEntry("Phonons", $"![plot]({name})");
        await store.AddAsync(entry);

        await store.DeleteAsync(entry.Id);

        Assert.True(File.Exists(_profile.AttachmentPath(name)));
    }

    // The words are the user's, whether or not the file is there right now.
    [Fact]
    public async Task LeaveAnEntryWithAMissingImageAsItIs()
    {
        var store = await _profile.CreateAsync();
        await store.AddAsync(TestProfile.AnEntry("Phonons", "![plot](a3f2c9d1b07e.png)"));

        store = (await _profile.OpenAsync()).Store;
        await store.AddAsync(TestProfile.AnEntry("Magnons"));

        Assert.Equal("![plot](a3f2c9d1b07e.png)", (await (await _profile.OpenAsync()).Store.GetAllAsync())[0].Body);
    }

    [Fact]
    public async Task BeAmongTheFoldersThatAreMeasured()
    {
        await _profile.AddImageAsync();

        var (_, folder, bytes) = DiaryCopies.KeptForever(_profile.Folder)
            .Single(kept => kept.Archive == Archive.Attachments);

        Assert.Equal(Path.Combine(_profile.Folder, "attachments"), folder);
        Assert.Equal(TestProfile.AnImage().Length, bytes);
    }
}
