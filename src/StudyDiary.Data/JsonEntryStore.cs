// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace StudyDiary.Data;

/// <summary>
/// The JSON implementation of <see cref="IProfileStore"/>: one profile's
/// folder, held whole in memory as its two DTOs and written whole on every
/// change (ARCHITECTURE). Made only by <see cref="CreateAsync"/>,
/// <see cref="OpenAsync"/> or <see cref="RestoreAsync"/>, so a half-loaded
/// store cannot exist.
/// </summary>
public sealed class JsonEntryStore : IProfileStore
{
    /// <summary>
    /// The <c>SchemaVersion</c> this app writes and understands. Bumped
    /// with every minor and major release, never a patch (DESIGN §7).
    /// </summary>
    internal const int CurrentSchemaVersion = 27;

    private readonly string _profileFolder;
    private readonly TimeProvider _clock;
    private readonly ProfileDto _header;
    private readonly PayloadDto _payload;
    private readonly AttachmentFolder _attachments;
    private readonly PaperFolder _papers;
    private readonly PaperTextFolder _paperTexts;
    private readonly CapturedFolder _captured;

    // Asked at each save, so a new choice holds from the next one on. Null for
    // an answer that is not known, when every copy stays.
    private readonly Func<int?> _copiesKept;

    // One save, backup or export at a time, in the order they were asked
    // for: a second save would otherwise write over the first one's
    // temporary files.
    private readonly SemaphoreSlim _turn = new(1, 1);
    private bool _isClosed;

    // The files as an older version wrote them, kept aside by the first save
    // (DESIGN §7); null when this version wrote them, and after that save.
    private ProfileFiles? _olderFiles;

    private JsonEntryStore(
        string profileFolder, TimeProvider clock,
        ProfileDto header, PayloadDto payload, ProfileFiles? readFrom,
        Func<int?>? copiesKept)
    {
        _profileFolder = profileFolder;
        _clock = clock;
        _header = header;
        _payload = payload;
        _attachments = new AttachmentFolder(profileFolder);
        _papers = new PaperFolder(profileFolder);
        _paperTexts = new PaperTextFolder(profileFolder);
        _captured = new CapturedFolder(profileFolder);
        _copiesKept = copiesKept ?? (() => RecoveryDepth.Fewest);
        _olderFiles = header.SchemaVersion < CurrentSchemaVersion ? readFrom : null;
    }

    /// <summary>
    /// Makes a new, empty profile in <paramref name="profileFolder"/>,
    /// creating the folder if needed, and returns its store.
    /// </summary>
    /// <param name="copiesKept">
    /// How many of the newest recovery copies to keep, asked at each save, or
    /// null for <see cref="RecoveryDepth.Fewest"/>. An answer of null keeps all.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The folder is not a full path.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The folder already holds a profile file or a recovery copy. Nothing is changed.
    /// </exception>
    public static async Task<IProfileStore> CreateAsync(
        string profileFolder, string name, TimeProvider clock, Func<int?>? copiesKept = null)
    {
        RequireFullPath(profileFolder);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(clock);

        if (HoldsAnythingOfOurs(profileFolder))
            throw new InvalidOperationException(
                $"{profileFolder} already holds a profile; creating one would overwrite it.");

        DiskSteps.CreateFolder(profileFolder);

        var header = new ProfileDto
        {
            SchemaVersion = CurrentSchemaVersion,
            Id = Guid.NewGuid(),
            Name = name,
            Encryption = ProfileDto.NoEncryption,
        };

        var store = new JsonEntryStore(
            profileFolder, clock, header, new PayloadDto(), readFrom: null, copiesKept);
        await store.SaveAsync();
        return store;
    }

    /// <summary>
    /// Opens the profile in <paramref name="profileFolder"/>, reading and
    /// checking both files. Never creates or changes either file; on damage
    /// it keeps copies of them under <c>damaged/</c> (ARCHITECTURE).
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The folder is not a full path.
    /// </exception>
    public static async Task<OpenOutcome> OpenAsync(
        string profileFolder, TimeProvider clock, Func<int?>? copiesKept = null)
    {
        RequireFullPath(profileFolder);
        ArgumentNullException.ThrowIfNull(clock);

        if (!HoldsAnythingOfOurs(profileFolder))
            return new OpenOutcome.NoProfile();

        try
        {
            var files = await ProfileFiles.ReadAsync(profileFolder);
            var version = ReadSchemaVersion(files.Header, DataLayout.HeaderPath(profileFolder));

            // Decided before the strict read, which would call a newer file
            // damaged, or worse, read one it misunderstands (DESIGN §7).
            if (version > CurrentSchemaVersion)
                return new OpenOutcome.Newer(version, CurrentSchemaVersion);

            var (header, payload) = Check(files);

            return new OpenOutcome.Opened(
                new JsonEntryStore(profileFolder, clock, header, payload, files, copiesKept),
                await FindOutsideChangeAsync(profileFolder, files, payload));
        }
        catch (RefusedFileException refusal)
        {
            // Kept before anything is said, so the folder in the message is
            // real whatever the user answers; with neither file there,
            // nothing is kept (DESIGN §7).
            var keptAt = HoldsAProfileFile(profileFolder)
                ? CopyFolders.CopyLiveFiles(profileFolder, DataLayout.DamagedFolderName, clock)
                : null;

            return new OpenOutcome.Damaged(
                refusal.ToDamageDetail(), keptAt, await NewestPassingCopyAsync(profileFolder));
        }
    }

    /// <summary>
    /// Whether <paramref name="copy"/> can be restored: the same check a
    /// profile faces when it opens. Changes nothing.
    /// </summary>
    public static async Task<CopyCheck> CheckCopyAsync(DiaryCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        try
        {
            var files = await copy.ReadFilesAsync();
            var version = ReadSchemaVersion(files.Header, DataLayout.HeaderFileName);
            if (version > CurrentSchemaVersion)
                return new CopyCheck.Newer(version, CurrentSchemaVersion);

            _ = Check(files);
            return new CopyCheck.Passed();
        }
        catch (RefusedFileException refusal)
        {
            return new CopyCheck.Refused(refusal.ToDamageDetail());
        }
    }

    /// <summary>
    /// Puts <paramref name="copy"/> back as the profile in
    /// <paramref name="profileFolder"/> and returns its store. Called only
    /// after the user accepts it: Open looks, Restore touches
    /// (ARCHITECTURE). What it replaces is first kept as a backup in
    /// <c>pre-restore/</c>. The copy is checked again and written through the
    /// ordinary save, so a restore is read back and copied like any other
    /// change. A store already open on the profile must be closed first.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The folder is not a full path.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The copy no longer passes the check. Nothing is changed.
    /// </exception>
    public static async Task<IProfileStore> RestoreAsync(
        string profileFolder, DiaryCopy copy, TimeProvider clock, Func<int?>? copiesKept = null)
    {
        RequireFullPath(profileFolder);
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(clock);

        ProfileFiles files;
        ProfileDto header;
        PayloadDto payload;
        try
        {
            files = await copy.ReadFilesAsync();
            (header, payload) = Check(files);
        }
        catch (RefusedFileException e)
        {
            // Changed since it was offered: not damage to report, since the
            // diary is unchanged and the next Open offers the next copy
            // (ARCHITECTURE).
            throw new InvalidOperationException(
                $"The copy from {copy.TakenAt:s} no longer passes the check; "
                + "nothing was changed.", e);
        }

        if (HoldsAProfileFile(profileFolder))
            await BackupFile.KeepBeforeRestoreAsync(profileFolder, clock);

        DiskSteps.CreateFolder(profileFolder);
        if (copy is BackupFile backup)
        {
            await backup.AddOtherFilesToAsync(profileFolder);
            await PaperCopies.AddToAsync(profileFolder, backup.FilePath, PdfsOf(payload.Papers));
        }

        var store = new JsonEntryStore(profileFolder, clock, header, payload, files, copiesKept);
        await store.SaveAsync();
        return store;
    }

    public Task<IReadOnlyList<Entry>> GetAllAsync() =>
        Task.FromResult(EntryMapping.ToEntries(_payload.Entries));

    public IAttachments Attachments => _attachments;

    public Task AddAsync(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return InTurnAsync(async () =>
        {
            RequireNotHeld(entry.Id);

            var dto = EntryMapping.ToDto(entry, []);
            _payload.Entries.Add(dto);
            await SaveOrTakeBackAsync(() => _payload.Entries.Remove(dto));
        });
    }

    public Task UpdateAsync(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return ReplaceAsync(entry, history => history);
    }

    public Task DeleteAsync(Guid id) => InTurnAsync(async () =>
    {
        _payload.Entries.RemoveAt(IndexOfHeldEntry(id));
        await SaveAsync();
    });

    public Task AppendReviewAsync(Guid entryId, ReviewRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return InTurnAsync(async () =>
        {
            var index = IndexOfHeldEntry(entryId);

            _payload.Entries[index].ReviewHistory.Add(EntryMapping.ToDto(record));
            await SaveAsync();
        });
    }

    public Task RecordReviewAsync(Entry entry, ReviewRecord record)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(record);

        return ReplaceAsync(entry, history => [.. history, EntryMapping.ToDto(record)]);
    }

    public Task UndoReviewAsync(Entry entry, ReviewRecord record)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(record);

        return ReplaceAsync(entry, history =>
            history.Count > 0 && EntryMapping.ToReviewRecord(history[^1]) == record
                ? history[..^1]
                : throw new InvalidOperationException(
                    $"The review to undo is not the latest of entry {entry.Id}."));
    }

    // The entry is copied as it is now, before it waits for its turn: another
    // answer or an undo may change it meanwhile, and its box would then be
    // saved without the record that belongs to it.
    private Task ReplaceAsync(
        Entry entry, Func<List<ReviewRecordDto>, List<ReviewRecordDto>> changeHistory)
    {
        var dto = EntryMapping.ToDto(entry, []);

        return InTurnAsync(async () =>
        {
            var index = IndexOfHeldEntry(dto.Id);

            var before = _payload.Entries[index];
            dto.ReviewHistory = changeHistory(before.ReviewHistory);
            _payload.Entries[index] = dto;
            await SaveOrTakeBackAsync(() => _payload.Entries[index] = before);
        });
    }

    public Task<int> CountReviewsAsync() => Task.FromResult(
        _payload.Entries.Sum(entry => entry.ReviewHistory.Count(review => !review.IsPractice)));

    public Task<IReadOnlyList<DayLog>> GetDayLogsAsync() =>
        Task.FromResult(DayLogMapping.ToDayLogs(_payload.DayLogs));

    public Task AddDayLogAsync(DayLog post)
    {
        ArgumentNullException.ThrowIfNull(post);

        return InTurnAsync(async () =>
        {
            if (_payload.DayLogs.Exists(dto => dto.Id == post.Id))
                throw new InvalidOperationException($"Log post {post.Id} is already held.");

            var dto = DayLogMapping.ToDto(post);
            _payload.DayLogs.Add(dto);
            await SaveOrTakeBackAsync(() => _payload.DayLogs.Remove(dto));
        });
    }

    public Task UpdateDayLogAsync(DayLog post)
    {
        ArgumentNullException.ThrowIfNull(post);

        return InTurnAsync(async () =>
        {
            var index = IndexOfHeldDayLog(post.Id);
            var before = _payload.DayLogs[index];
            _payload.DayLogs[index] = DayLogMapping.ToDto(post);
            await SaveOrTakeBackAsync(() => _payload.DayLogs[index] = before);
        });
    }

    public Task DeleteDayLogAsync(Guid id) => InTurnAsync(async () =>
    {
        _payload.DayLogs.RemoveAt(IndexOfHeldDayLog(id));
        await SaveAsync();
    });

    public Task<IReadOnlyList<Paper>> GetPapersAsync() =>
        Task.FromResult(PaperMapping.ToPapers(_payload.Papers));

    public IPaperFiles PaperFiles => _papers;

    public IPaperTexts PaperTexts => _paperTexts;

    public Task AddPaperAsync(Paper paper)
    {
        ArgumentNullException.ThrowIfNull(paper);

        return InTurnAsync(async () =>
        {
            if (HoldsPaper(paper.Id))
                throw new InvalidOperationException($"Paper {paper.Id} is already held.");

            var dto = PaperMapping.ToDto(paper);
            _payload.Papers.Add(dto);
            await SaveOrTakeBackAsync(() => _payload.Papers.Remove(dto));
        });
    }

    public Task UpdatePaperAsync(Paper paper)
    {
        ArgumentNullException.ThrowIfNull(paper);

        return InTurnAsync(async () =>
        {
            var index = IndexOfHeldPaper(paper.Id);
            var before = _payload.Papers[index];
            _payload.Papers[index] = PaperMapping.ToDto(paper);
            await SaveOrTakeBackAsync(() => _payload.Papers[index] = before);
        });
    }

    public Task DeletePaperAsync(Guid id, IReadOnlyList<Entry> writtenFromIt)
    {
        ArgumentNullException.ThrowIfNull(writtenFromIt);

        return InTurnAsync(async () =>
        {
            var paper = IndexOfHeldPaper(id);
            var changed = writtenFromIt.ToDictionary(entry => IndexOfHeldEntry(entry.Id));

            // Whatever still links to it would make a file this app refuses.
            if (_payload.Entries.Where((dto, index) =>
                    (changed.TryGetValue(index, out var entry) ? entry.Source?.PaperId : dto.Source?.PaperId) == id).Any())
                throw new InvalidOperationException($"An entry still links to paper {id}.");

            foreach (var (index, entry) in changed)
                _payload.Entries[index] = EntryMapping.ToDto(entry, _payload.Entries[index].ReviewHistory);
            _payload.Papers.RemoveAt(paper);
            await SaveAsync();
        });
    }

    public string ProfileName => _header.Name;

    public async Task<IReadOnlyList<LostEntry>> FindLostEntriesAsync(DiaryCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        // In the background, because every copy may be looked through in turn.
        var (_, payload) = await Task.Run(async () => Check(await copy.ReadFilesAsync()));
        var held = _payload.Entries.Select(dto => dto.Id).ToHashSet();

        return EntryMapping.ToEntries(payload.Entries)
            .Zip(payload.Entries, (entry, dto) => new LostEntry(
                entry, dto, payload.Papers.Find(paper => paper.Id == dto.Source?.PaperId), copy))
            .Where(lost => !held.Contains(lost.Entry.Id))
            .ToList();
    }

    public Task BringBackAsync(LostEntry lost)
    {
        ArgumentNullException.ThrowIfNull(lost);

        return InTurnAsync(async () =>
        {
            RequireNotHeld(lost.Entry.Id);

            // Its paper too, when that is gone: the source would name nothing.
            var paper = lost.PaperDto is { } dto && !HoldsPaper(dto.Id) ? dto : null;

            if (lost.Copy is BackupFile backup)
            {
                var pdf = paper is null ? [] : PdfsOf([paper]);
                await TryAddFilesAsync(backup,
                    [
                        .. AttachmentName.In(lost.Entry).Select(DataLayout.AttachmentInBackup),
                        .. pdf.Select(DataLayout.PaperInBackup),
                    ]);
                await PaperCopies.AddToAsync(_profileFolder, backup.FilePath, pdf);
            }

            if (paper is not null)
                _payload.Papers.Add(paper);
            _payload.Entries.Add(lost.Dto);
            await SaveAsync();
        });
    }

    // A deleted entry's images are normally still here. They are not when the
    // backup is of an earlier diary, on a disk that was lost. The words come
    // back even when the stick is gone by now, and the entry then says which
    // image is missing.
    private async Task TryAddFilesAsync(BackupFile backup, HashSet<string> wanted)
    {
        if (wanted.Count == 0)
            return;

        try
        {
            await backup.AddOtherFilesToAsync(_profileFolder, wanted.Contains);
        }
        catch (Exception e) when (
            e is IOException or UnauthorizedAccessException or InvalidDataException or RefusedFileException)
        {
        }
    }

    public async Task<TakenIn> TakeInCapturedAsync()
    {
        var entries = new List<Entry>();
        var posts = new List<DayLog>();
        IReadOnlyList<string> unreadable = [];

        await InTurnAsync(async () =>
        {
            (var captured, unreadable) = await _captured.ReadAsync();

            // One that is held was saved just before a crash, or its file
            // could not be deleted the last time.
            foreach (var one in captured)
            {
                if (one.Entry is { } entry && !_payload.Entries.Exists(dto => dto.Id == entry.Id))
                {
                    _payload.Entries.Add(EntryMapping.ToDto(entry, []));
                    entries.Add(entry);
                }
                else if (one.Post is { } post && !_payload.DayLogs.Exists(dto => dto.Id == post.Id))
                {
                    _payload.DayLogs.Add(DayLogMapping.ToDto(post));
                    posts.Add(post);
                }
            }

            if (entries.Count + posts.Count > 0)
                await SaveAsync();

            // Only now that the diary holds them.
            foreach (var one in captured)
                DiskSteps.DeleteOutdated(one.File);
        });

        return new TakenIn(entries, posts, unreadable);
    }

    public Task BackUpAsync(string file)
    {
        if (!Path.IsPathFullyQualified(file))
            throw new ArgumentException("The backup must be a full path.", nameof(file));

        return InTurnAsync(() => BackupFile.WriteAsync(file, _profileFolder, _clock));
    }

    public Task BackUpAutomaticallyAsync(string chosenFolder) => InTurnAsync(async () =>
    {
        if (_payload.Entries.Count > 0 || _payload.DayLogs.Count > 0 || _payload.Papers.Count > 0)
            await AutomaticBackups.BackUpIfChangedAsync(
                chosenFolder, _profileFolder, _header.Id, _clock);
    });

    public DiaryCopy? NewestAutomaticBackup(string chosenFolder) =>
        AutomaticBackups.OfDiary(chosenFolder, _profileFolder, _header.Id).LastOrDefault();

    public bool IsOwnAutomaticBackup(DiaryCopy copy, string chosenFolder) =>
        copy is BackupFile backup
        && AutomaticBackups.OfDiary(chosenFolder, _profileFolder, _header.Id).Contains(backup);

    public async Task<string> ExportAsync(string chosenFolder, IReadOnlySet<Guid>? only = null)
    {
        var exported = "";
        await InTurnAsync(async () => exported = await MarkdownExport.WriteAsync(
            chosenFolder,
            EntryMapping.ToEntries(_payload.Entries)
                .Where(entry => only is null || only.Contains(entry.Id)),
            PaperMapping.ToPapers(_payload.Papers),
            _attachments,
            _clock));
        return exported;
    }

    public async Task<string> ExportLogAsync(string chosenFolder)
    {
        var exported = "";
        await InTurnAsync(async () => exported = await LogExport.WriteAsync(
            chosenFolder, DayLogMapping.ToDayLogs(_payload.DayLogs), _attachments, _clock));
        return exported;
    }

    public Task CloseAsync() => InTurnAsync(() =>
    {
        _isClosed = true;
        return Task.CompletedTask;
    });

    // Runs one thing at a time. A closed store refuses: what it holds may no
    // longer be what is on disk, and saving would undo a restore.
    private async Task InTurnAsync(Func<Task> action)
    {
        await _turn.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(_isClosed, this);
            await action();
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    /// The whole check a profile's two files face, for a save's read-back
    /// and the recovery copies: a version this app reads, then each file
    /// strictly, then every entry, log post and paper rebuilt through the Domain (ARCHITECTURE).
    /// Open makes the same checks but answers a newer version as an outcome.
    /// </summary>
    /// <exception cref="RefusedFileException">
    /// Either file is refused, including a header newer than this app reads;
    /// the exception names which.
    /// </exception>
    internal static async Task<(ProfileDto Header, PayloadDto Payload)> ReadAndCheckAsync(
        string headerPath, string payloadPath) =>
        Check(await ProfileFiles.ReadAsync(headerPath, payloadPath), headerPath, payloadPath);

    // The same over files already read; a copy's are called by their names.
    internal static (ProfileDto Header, PayloadDto Payload) Check(
        ProfileFiles files,
        string headerPath = DataLayout.HeaderFileName,
        string payloadPath = DataLayout.PayloadFileName)
    {
        var version = ReadSchemaVersion(files.Header, headerPath);

        if (version > CurrentSchemaVersion)
            throw new RefusedFileException(headerPath, new JsonException(
                $"{headerPath} has schemaVersion {version}; this app reads up to "
                + $"{CurrentSchemaVersion}.",
                path: "$.schemaVersion", lineNumber: null, bytePositionInLine: null));

        return (CheckHeader(files.Header, headerPath), CheckPayload(files.Payload, payloadPath));
    }

    /// <summary>
    /// The <c>schemaVersion</c> of a header, read on its own before anything
    /// else in the file is judged, so a newer file is recognised rather than
    /// refused as damaged (ARCHITECTURE).
    /// </summary>
    /// <exception cref="RefusedFileException">
    /// The file is not valid JSON, or its version is missing, repeated, null,
    /// not an integer, or below 1.
    /// </exception>
    internal static int ReadSchemaVersion(byte[] headerBytes, string headerPath)
    {
        try
        {
            var probe = Parse(headerBytes, headerPath, StudyDiaryJson.Context.VersionProbeDto);

            return probe.SchemaVersion >= 1
                ? probe.SchemaVersion
                : throw new JsonException(
                    $"{headerPath} has schemaVersion {probe.SchemaVersion}; "
                    + "no release writes below 1.",
                    path: "$.schemaVersion", lineNumber: null, bytePositionInLine: null);
        }
        catch (JsonException e)
        {
            throw new RefusedFileException(headerPath, e);
        }
    }

    private void RequireNotHeld(Guid id)
    {
        if (_payload.Entries.Exists(dto => dto.Id == id))
            throw new InvalidOperationException($"Entry {id} is already held.");
    }

    // A wrong id is a bug in the caller, refused before anything changes
    // (ARCHITECTURE).
    private int IndexOfHeldEntry(Guid id)
    {
        var index = _payload.Entries.FindIndex(dto => dto.Id == id);

        return index >= 0
            ? index
            : throw new KeyNotFoundException($"No entry {id} is held.");
    }

    private int IndexOfHeldDayLog(Guid id)
    {
        var index = _payload.DayLogs.FindIndex(dto => dto.Id == id);

        return index >= 0
            ? index
            : throw new KeyNotFoundException($"No log post {id} is held.");
    }

    private bool HoldsPaper(Guid id) => _payload.Papers.Exists(dto => dto.Id == id);

    private int IndexOfHeldPaper(Guid id)
    {
        var index = _payload.Papers.FindIndex(dto => dto.Id == id);

        return index >= 0
            ? index
            : throw new KeyNotFoundException($"No paper {id} is held.");
    }

    private static List<string> PdfsOf(IEnumerable<PaperDto> papers) =>
        [.. papers.Select(paper => paper.Pdf?.File).OfType<string>()];

    // On another thread, since the window is what usually asks, and a diary of
    // many years takes long enough to be felt (ARCHITECTURE). Nothing changes
    // what is held meanwhile, because only one thing has its turn.
    private Task SaveAsync()
    {
        var copiesKept = _copiesKept();
        return Task.Run(() => SaveAsync(copiesKept));
    }

    // What the disk refused is taken out of memory again. The user was told it
    // is not saved, and the next save must not write it beside their second try.
    private async Task SaveOrTakeBackAsync(Action takeBack)
    {
        try
        {
            await SaveAsync();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            takeBack();
            throw;
        }
    }

    private async Task SaveAsync(int? copiesKept)
    {
        var headerPath = DataLayout.HeaderPath(_profileFolder);
        var payloadPath = DataLayout.PayloadPath(_profileFolder);
        var headerTemp = headerPath + DataLayout.TempFileSuffix;
        var payloadTemp = payloadPath + DataLayout.TempFileSuffix;

        // An older version's files are kept first: this save locks the app
        // that wrote them out (DESIGN §7).
        if (_olderFiles is not null)
        {
            await CopyFolders.KeepAsync(
                _olderFiles, _profileFolder, DataLayout.PreUpgradeFolderName, _clock);
            _olderFiles = null;
        }

        // This app's version, never the one read from disk: the header must
        // describe the content written beside it (DESIGN §7).
        _header.SchemaVersion = CurrentSchemaVersion;

        try
        {
            await DiskSteps.WriteAsync(headerTemp, JsonSerializer.SerializeToUtf8Bytes(
                _header, StudyDiaryJson.Context.ProfileDto));
            await DiskSteps.WriteAsync(payloadTemp, JsonSerializer.SerializeToUtf8Bytes(
                _payload, StudyDiaryJson.Context.PayloadDto));
            await ReadAndCheckAsync(headerTemp, payloadTemp);
        }
        catch (JsonException e)
        {
            throw new InvalidOperationException(
                "A save produced files this app cannot read back. Neither file was replaced.", e);
        }

        await DiskSteps.ReplaceAsync(headerTemp, headerPath);
        await DiskSteps.ReplaceAsync(payloadTemp, payloadPath);

        // Only after both renames, so the newest copy is always a save that
        // passed the read-back (ARCHITECTURE).
        CopyFolders.CopyLiveFiles(_profileFolder, DataLayout.RecoveryFolderName, _clock);
        if (copiesKept is { } newestKept)
            CopyFolders.PruneRecoveryCopies(_profileFolder, newestKept);
    }

    // Newest first through the full check, so a copy saved by a newer build
    // is passed over like a damaged one (ARCHITECTURE). Null when none passes.
    private static async Task<RecoveryCopy?> NewestPassingCopyAsync(string profileFolder)
    {
        foreach (var copy in Enumerable.Reverse(CopyFolders.RecoveryCopies(profileFolder)))
        {
            if (await CheckCopyAsync(copy) is CopyCheck.Passed)
                return copy;
        }

        return null;
    }

    // Every save copies the files it wrote, so a difference from the newest
    // copy was not made by a save (ARCHITECTURE). Null when there is none, or
    // no copy to compare with.
    private static async Task<OutsideChange?> FindOutsideChangeAsync(
        string profileFolder, ProfileFiles files, PayloadDto payload)
    {
        if (CopyFolders.RecoveryCopies(profileFolder).LastOrDefault() is not { } newest)
            return null;

        try
        {
            var lastSaved = await newest.ReadFilesAsync();
            return files.Payload.AsSpan().SequenceEqual(lastSaved.Payload)
                ? null
                : OutsideChange.Between(Check(lastSaved).Payload, payload);
        }
        catch (RefusedFileException)
        {
            return null;
        }
    }

    // Each file's part of the check catches whatever it refuses and names the
    // file on it, so a check added inside is named without anyone remembering
    // to (ARCHITECTURE).
    private static ProfileDto CheckHeader(byte[] headerBytes, string headerPath)
    {
        try
        {
            var header = Parse(headerBytes, headerPath, StudyDiaryJson.Context.ProfileDto);

            // A truly encrypted file comes from a newer version and was turned
            // away by the probe, so anything else here is a hand-edit (ARCHITECTURE).
            if (header.Encryption != ProfileDto.NoEncryption)
                throw new JsonException(
                    $"{headerPath} has encryption '{header.Encryption}'; this version reads only "
                    + $"'{ProfileDto.NoEncryption}'.",
                    path: "$.encryption", lineNumber: null, bytePositionInLine: null);

            return header;
        }
        catch (JsonException e)
        {
            throw new RefusedFileException(headerPath, e);
        }
    }

    private static PayloadDto CheckPayload(byte[] payloadBytes, string payloadPath)
    {
        try
        {
            var payload = Parse(payloadBytes, payloadPath, StudyDiaryJson.Context.PayloadDto);
            _ = EntryMapping.ToEntries(payload.Entries);
            _ = DayLogMapping.ToDayLogs(payload.DayLogs);
            _ = PaperMapping.ToPapers(payload.Papers);
            PaperMapping.RequirePapersOf(payload.Entries, payload.Papers);

            return payload;
        }
        catch (JsonException e)
        {
            throw new RefusedFileException(payloadPath, e);
        }
    }

    // A file that is only `null` parses without complaint; it is damage.
    private static T Parse<T>(byte[] bytes, string path, JsonTypeInfo<T> typeInfo)
        where T : class =>
        JsonSerializer.Deserialize(WithoutByteOrderMark(bytes), typeInfo)
            ?? throw new JsonException($"{path} holds only null.");

    // A UTF-8 byte-order mark is skipped, not refused (ARCHITECTURE): some
    // editors add one, and the reader would otherwise call the file damaged.
    private static ReadOnlySpan<byte> WithoutByteOrderMark(ReadOnlySpan<byte> bytes) =>
        bytes.StartsWith(Encoding.UTF8.Preamble)
            ? bytes[Encoding.UTF8.Preamble.Length..]
            : bytes;

    private static void RequireFullPath(string profileFolder)
    {
        if (!Path.IsPathFullyQualified(profileFolder))
            throw new ArgumentException(
                "The profile folder must be a full path.", nameof(profileFolder));
    }

    private static bool HoldsAProfileFile(string profileFolder) =>
        File.Exists(DataLayout.HeaderPath(profileFolder))
        || File.Exists(DataLayout.PayloadPath(profileFolder));

    // A recovery copy counts, since a diary lived here; damaged/ and
    // pre-upgrade/ do not, being archives (ARCHITECTURE).
    private static bool HoldsAnythingOfOurs(string profileFolder) =>
        HoldsAProfileFile(profileFolder) || CopyFolders.RecoveryCopies(profileFolder).Count > 0;
}
