// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Data;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Writing an entry from a passage, beside the page it is on. It asks for the
/// question and the user's own words. The passage goes below them, as text or
/// as a picture, or is left out (DESIGN §9).
/// </summary>
public sealed class PassageEntryViewModel : WritingViewModel
{
    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly Paper _paper;
    private readonly Action<Entry> _added;

    private Passage? _passage;
    private Func<Task<byte[]>>? _cutOut;
    private PassageUse _use;
    private byte[]? _picture;
    private bool _isSaving;
    private ImmutableArray<HiddenPart> _hidden = [];

    /// <param name="added">Told of the entry once it is saved.</param>
    internal PassageEntryViewModel(
        IEntryStore store, IFilePicker files, TimeProvider clock, Paper paper,
        SymbolsViewModel symbols, Action<Entry> added)
        : base(store.Attachments, files, title: "", body: "", tags: "", SourcePickerViewModel.Empty(), symbols)
    {
        _store = store;
        _clock = clock;
        _paper = paper;
        _added = added;
    }

    /// <summary>What it is about, or null while nothing is picked.</summary>
    public Passage? Passage
    {
        get => _passage;
        private set
        {
            if (!SetField(ref _passage, value))
                return;

            OnPropertyChanged(nameof(HasPassage));
            OnPropertyChanged(nameof(CanUseText));
            OnPropertyChanged(nameof(SourceText));
        }
    }

    public bool HasPassage => Passage is not null;

    /// <summary>Such as "Author 2024, p. 3".</summary>
    public string SourceText =>
        Passage is null ? "" : $"{MarkdownReader.PlainFirstLine(_paper.ShortName)}, p. {Passage.Page}";

    /// <summary>
    /// Takes up a passage in place of the one before. The words typed so far
    /// stay: picking a better paragraph must not cost them.
    /// </summary>
    /// <param name="cutOut">Makes the picture of it, when it is asked for.</param>
    internal void TakeUp(Passage passage, Func<Task<byte[]>> cutOut)
    {
        _cutOut = cutOut;
        Picture = null;
        Hidden = [];
        ImageProblem = null;
        Passage = passage;
        Use = passage.Text is null ? PassageUse.Picture : PassageUse.Text;
    }

    // What is kept of it

    /// <summary>False for a figure.</summary>
    public bool CanUseText => Passage?.Text is not null;

    public PassageUse Use
    {
        get => _use;
        private set
        {
            _use = value;
            OnPropertyChanged(nameof(UsesText));
            OnPropertyChanged(nameof(UsesPicture));
            OnPropertyChanged(nameof(LeavesOut));
            OnPropertyChanged(nameof(CanSave));
            if (value == PassageUse.Picture)
                ShowPicture();
        }
    }

    public bool UsesText => Use == PassageUse.Text;

    public bool UsesPicture => Use == PassageUse.Picture;

    public bool LeavesOut => Use == PassageUse.LeftOut;

    public void UseText() => Use = PassageUse.Text;

    public void UsePicture() => Use = PassageUse.Picture;

    public void LeaveOut() => Use = PassageUse.LeftOut;

    /// <summary>The picture as a PNG, or null until it is made.</summary>
    public byte[]? Picture
    {
        get => _picture;
        private set
        {
            if (SetField(ref _picture, value))
                OnPropertyChanged(nameof(HasPicture));
        }
    }

    public bool HasPicture => Picture is not null;

    /// <summary>What of the picture review will cover.</summary>
    public ImmutableArray<HiddenPart> Hidden
    {
        get => _hidden;
        private set
        {
            if (SetField(ref _hidden, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    // A figure with parts hidden asks for them, so it needs no other question.
    private protected override bool HasMoreThanWords => UsesPicture && Hidden.Length > 0;

    public void StartHidingInPicture()
    {
        if (Picture is not { } picture)
            return;

        Hiding = new HidingViewModel(
            SourceText, () => new MemoryStream(picture), Hidden,
            done: hidden =>
            {
                Hidden = hidden;
                Hiding = null;
            },
            cancelled: () => Hiding = null);
    }

    // Entered from a click, so it only awaits (ARCHITECTURE).
    private async void ShowPicture() => await MakePictureAsync();

    // Null when the paper was closed first, or something else was picked.
    internal async Task<byte[]?> MakePictureAsync()
    {
        if (Picture is not null || _cutOut is not { } cutOut)
            return Picture;

        try
        {
            var picture = await cutOut();
            if (_cutOut != cutOut)
                return null;

            Picture = picture;
        }
        catch (OperationCanceledException)
        {
        }

        return Picture;
    }

    // Saving

    public override async Task SaveAsync()
    {
        // The picture may take a moment, in which a second click must not add
        // the entry twice.
        if (_isSaving || Passage is not { } passage)
            return;

        _isSaving = true;
        try
        {
            if (await KeptAsync(passage) is { } kept)
                await SaveAsync(passage, kept);
        }
        finally
        {
            _isSaving = false;
        }
    }

    // What of the passage goes into the body, or null when its picture could
    // not be kept. The sheet then stays, and says why.
    private async Task<string?> KeptAsync(Passage passage)
    {
        switch (Use)
        {
            case PassageUse.Text:
                return Formatting.Quote(passage.Text!);

            case PassageUse.Picture:
                return await MakePictureAsync() is { } picture
                    ? await AddImagesAsync(
                        [new($"From {SourceText}", () => Task.FromResult<Stream>(new MemoryStream(picture))) { Hidden = Hidden }])
                    : null;

            default:
                return "";
        }
    }

    private async Task SaveAsync(Passage passage, string kept)
    {
        var now = _clock.GetLocalNow();
        // A figure with parts hidden is what the entry asks.
        var isAsked = HasMoreThanWords;
        var title = isAsked ? Formatting.BelowIt(Title, kept) : Title;
        var body = string.Join("\n\n", new[] { Body.TrimEnd(), isAsked ? "" : kept }.Where(part => part.Length > 0));
        var entry = Entry.Create(title, body, DateOnly.FromDateTime(now.DateTime), now);
        entry.SetTags(TagText.Read(Tags));
        entry.SetSource(Domain.Entries.Source.From(_paper.Id, passage.Page));

        // Emptied before the save, like a new entry's sheet.
        Title = "";
        Body = "";
        Tags = "";
        PutAside();

        await _store.AddAsync(entry);
        _added(entry);
    }

    // The words stay until something is picked again, as a new entry's do.
    public override void Cancel() => PutAside();

    /// <summary>Lets go of the passage, and keeps the words.</summary>
    internal void PutAside()
    {
        _cutOut = null;
        ImageProblem = null;
        Passage = null;
        Picture = null;
        Hidden = [];
        Hiding = null;
    }
}
