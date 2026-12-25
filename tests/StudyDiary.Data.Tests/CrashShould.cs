// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.Data.Tests;

/// <summary>
/// The app dies at every step of everything it writes, one step per run, and
/// the diary must open every time with either the old content or the new
/// (DESIGN §7).
/// </summary>
public class CrashShould
{
    private sealed class Crash : Exception;

    // More steps than any operation here takes, so a test that never gets to
    // the end fails instead of running on.
    private const int TooManySteps = 200;

    // Runs the action again and again on a fresh profile, dying one step
    // later each time, until a run gets to the end. A step that fills a file
    // leaves half of it behind.
    private static async Task AtEveryStepAsync(
        Func<TestProfile, Task<Func<Task>>> prepare, Func<TestProfile, Task> check)
    {
        for (var lastStep = 0; lastStep < TooManySteps; lastStep++)
        {
            using var profile = new TestProfile();
            var action = await prepare(profile);
            if (!await DiesAtAsync(lastStep, action))
            {
                Assert.True(lastStep > 3, "The action wrote almost nothing.");
                return;
            }

            await check(profile);
        }

        Assert.Fail("The action never got to its end.");
    }

    private static async Task<bool> DiesAtAsync(int lastStep, Func<Task> action)
    {
        var step = 0;
        DiskSteps.BeforeEachStep.Value = (path, writesContent) =>
        {
            if (step++ < lastStep)
                return;

            if (writesContent)
                File.WriteAllText(path, "half a fi");

            throw new Crash();
        };

        try
        {
            await action();
            return false;
        }
        catch (Crash)
        {
            return true;
        }
        finally
        {
            DiskSteps.BeforeEachStep.Value = null;
        }
    }

    private static async Task RequireOneOfAsync(
        TestProfile profile, params string[][] allowed)
    {
        var titles = await profile.TitlesOnDiskAsync();
        Assert.Contains(titles, allowed.AsEnumerable());

        // And it can still be saved to, whatever was left lying about.
        await (await profile.OpenAsync()).Store.AddAsync(TestProfile.AnEntry("After"));
        Assert.Equal(titles.Append("After"), await profile.TitlesOnDiskAsync());
    }

    [Fact]
    public Task LeaveADiaryThatOpensWhenItHitsASave() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateWithAsync("Old");
            return () => store.AddAsync(TestProfile.AnEntry("New"));
        },
        profile => RequireOneOfAsync(profile, ["Old"], ["Old", "New"]));

    // The box and the history move together or not at all.
    [Fact]
    public Task LeaveTheBoxAndItsRecordTogetherWhenItHitsAnAnswer() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateAsync();
            var entry = TestProfile.AnEntry("Q");
            await store.AddAsync(entry);
            var pass = APassOf(entry);
            entry.ApplyReview(new ReviewState(pass.BoxAfter, pass.ReviewedOn));
            return () => store.RecordReviewAsync(entry, pass);
        },
        RequireAnsweredOrNotAsync);

    [Fact]
    public Task LeaveAnAnswerWholeOrUndoneWhenItHitsAnUndo() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateAsync();
            var entry = TestProfile.AnEntry("Q");
            var before = entry.ReviewState;
            await store.AddAsync(entry);
            var pass = APassOf(entry);
            entry.ApplyReview(new ReviewState(pass.BoxAfter, pass.ReviewedOn));
            await store.RecordReviewAsync(entry, pass);

            entry.ApplyReview(before);
            return () => store.UndoReviewAsync(entry, pass);
        },
        RequireAnsweredOrNotAsync);

    private static ReviewRecord APassOf(Entry entry) => new(
        new DateOnly(2026, 12, 22), ReviewOutcome.Pass, entry.ReviewState.Box, entry.ReviewState.Box + 1,
        IsPractice: false);

    private static async Task RequireAnsweredOrNotAsync(TestProfile profile)
    {
        await RequireOneOfAsync(profile, ["Q"]);
        var (_, payload) = await JsonEntryStore.ReadAndCheckAsync(
            profile.HeaderPath, profile.PayloadPath);
        var dto = payload.Entries[0];
        Assert.Contains(
            (dto.ReviewState.Box, dto.ReviewHistory.Count), new[] { (3, 0), (4, 1) });
    }

    [Fact]
    public Task LeaveADiaryThatOpensWhenItHitsAnUpgrade() => AtEveryStepAsync(
        async profile =>
        {
            await profile.CreateWithAsync("Old");
            File.WriteAllText(profile.HeaderPath, File.ReadAllText(profile.HeaderPath).Replace(
                $"\"schemaVersion\": {JsonEntryStore.CurrentSchemaVersion}",
                $"\"schemaVersion\": {JsonEntryStore.CurrentSchemaVersion - 1}"));
            var store = (await profile.OpenAsync()).Store;
            return () => store.AddAsync(TestProfile.AnEntry("New"));
        },
        profile => RequireOneOfAsync(profile, ["Old"], ["Old", "New"]));

    [Fact]
    public Task LeaveTheDiaryAloneWhenItHitsABackup() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateWithAsync("Old");
            await store.BackUpAutomaticallyAsync(profile.Chosen);
            await store.AddAsync(TestProfile.AnEntry("New"));
            // Two backups, since one alone takes few steps.
            return async () =>
            {
                await store.BackUpAutomaticallyAsync(profile.Chosen);
                await store.BackUpAsync(Path.Combine(profile.Chosen, "mine.zip"));
            };
        },
        async profile =>
        {
            // Every file with a backup's name is a whole backup.
            foreach (var backup in AutomaticBackups.AllIn(profile.Chosen))
                Assert.IsType<CopyCheck.Passed>(await JsonEntryStore.CheckCopyAsync(backup));

            await RequireOneOfAsync(profile, ["Old", "New"]);
        });

    [Fact]
    public Task LeaveADiaryThatOpensWhenItHitsARestore() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateWithAsync("Restored");
            var archive = Path.Combine(profile.Folder, "damaged", "x");
            Directory.CreateDirectory(archive);
            File.WriteAllText(Path.Combine(archive, "payload.json"), "kept");
            var path = Path.Combine(profile.Chosen, "backup.zip");
            await store.BackUpAsync(path);
            Directory.Delete(archive, recursive: true);
            await store.AddAsync(TestProfile.AnEntry("Written since"));

            return () => JsonEntryStore.RestoreAsync(
                profile.Folder, BackupFile.At(path), profile.Clock);
        },
        profile => RequireOneOfAsync(profile, ["Restored"], ["Restored", "Written since"]));

    // Every file with an image's name is a whole image.
    [Fact]
    public Task LeaveNoHalfAnImageWhenItHitsTheKeepingOfOne() => AtEveryStepAsync(
        async profile =>
        {
            await profile.CreateWithAsync("Old");
            return async () =>
            {
                await profile.AddImageAsync();
                await profile.AddImageAsync();
            };
        },
        async profile =>
        {
            var folder = Path.Combine(profile.Folder, "attachments");
            foreach (var file in Directory.Exists(folder) ? Directory.GetFiles(folder) : [])
            {
                if (AttachmentName.IsOne(Path.GetFileName(file)))
                    Assert.Equal(TestProfile.AnImage(), File.ReadAllBytes(file));
            }

            await RequireOneOfAsync(profile, ["Old"]);
        });

    // Every copy of a paper with a paper's name is a whole one, or a restore
    // would hand back half a paper.
    [Fact]
    public Task LeaveNoHalfAPaperBesideTheBackups() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateWithAsync("Old");
            await store.AddPaperAsync(TestProfile.APaper(await profile.AddPdfAsync()));
            return () => store.BackUpAutomaticallyAsync(profile.Chosen);
        },
        async profile =>
        {
            foreach (var file in Directory.GetFiles(profile.Chosen, "*.pdf", SearchOption.AllDirectories))
                Assert.Equal(TestProfile.APdf(), File.ReadAllBytes(file));

            // Nor a backup without the paper it names.
            if (AutomaticBackups.AllIn(profile.Chosen).Count > 0)
                Assert.Single(Directory.GetFiles(profile.Chosen, "*.pdf", SearchOption.AllDirectories));

            await RequireOneOfAsync(profile, ["Old"]);
        });

    [Fact]
    public Task LeaveSettingsThatCanBeReadWhenItHitsAChangeOfThem() => AtEveryStepAsync(
        async profile =>
        {
            var settings = await AppSettings.LoadAsync(profile.Folder);
            await settings.SetAutomaticBackupFolderAsync("/old");
            // Three changes, since one alone is two steps.
            return async () =>
            {
                await settings.SetAutomaticBackupFolderAsync("/old");
                await settings.SetAutomaticBackupFolderAsync("/new");
                await settings.SetAutomaticBackupFolderAsync("/new");
            };
        },
        async profile =>
        {
            var settings = await AppSettings.LoadAsync(profile.Folder);
            Assert.False(settings.CouldNotBeRead);
            Assert.Contains(settings.AutomaticBackupFolder, new[] { "/old", "/new" });
        });

    // Whenever it dies, the thought is in the diary or still waiting, and the
    // next start ends with exactly one of it.
    [Fact]
    public Task NeitherLoseNorDoubleAThoughtWhenItHitsTheTakingIn() => AtEveryStepAsync(
        async profile =>
        {
            var store = await profile.CreateWithAsync("Old");
            await new CapturedFolder(profile.Folder).KeepAsync(AThought());
            return () => store.TakeInCapturedAsync();
        },
        async profile =>
        {
            var store = (await profile.OpenAsync()).Store;
            await store.TakeInCapturedAsync();

            Assert.Equal(["Old", ""], await TestProfile.TitlesInAsync(store));
        });

    // What the diary finds is a whole thought or none, never a half one.
    [Fact]
    public Task LeaveNoHalfAThoughtWhenItHitsTheKeepingOfOne() => AtEveryStepAsync(
        async profile =>
        {
            await profile.CreateWithAsync("Old");
            var captures = new CapturedFolder(profile.Folder);
            return async () =>
            {
                await captures.KeepAsync(AThought());
                await captures.KeepAsync(AThought());
            };
        },
        async profile =>
        {
            var taken = await (await profile.OpenAsync()).Store.TakeInCapturedAsync();

            Assert.Empty(taken.Unreadable);
            Assert.All(taken.Entries, entry => Assert.Equal("A thought", entry.Body));
        });

    private static Entry AThought() =>
        Entry.Create("", "A thought", new DateOnly(2026, 12, 22), TestProfile.Start);
}
