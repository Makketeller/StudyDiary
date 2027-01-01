// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The writing sheet (DESIGN §10): the words, tags and source of one entry
/// while they are being written, a new entry's or an old one's, or the words of
/// one log post, which has none of the rest. It holds its own copies, so nothing
/// is touched until they are saved.
/// </summary>
public abstract class WritingViewModel : ViewModelBase
{
    private readonly IFilePicker _files;
    private readonly WritingPanels _panels;

    private string _title;
    private string _body;
    private string _tags;
    private string? _problem;
    private bool _isAddingImages;
    private bool _isTakingScreenshot;
    private protected bool IsSaving { get; private set; }
    private HidingViewModel? _hiding;
    private MoleculeViewModel? _molecule;
    private GraphViewModel? _graph;

    private protected WritingViewModel(
        IAttachments attachments, IFilePicker files, string title, string body, string tags,
        SourcePickerViewModel source, WritingPanels panels)
    {
        Attachments = attachments;
        _files = files;
        _panels = panels;
        _title = title;
        _body = body;
        _tags = tags;
        Source = source;
    }

    /// <summary>The symbol panel at the side.</summary>
    public SymbolsViewModel Symbols => _panels.Symbols;

    /// <summary>The panel of constants, which takes its place.</summary>
    public ConstantsViewModel Constants => _panels.Constants;

    /// <summary>How large its texts are shown.</summary>
    public WritingZoom Zoom => _panels.Zoom;

    /// <summary>
    /// The day a log post belongs to, over its text, or null for an entry.
    /// </summary>
    public virtual string? LogDay => null;

    /// <summary>What the empty text box says.</summary>
    public virtual string BodyHint => LogDay is null ? "What did you learn?" : "How was the day?";

    public string Title
    {
        get => _title;
        set
        {
            if (SetField(ref _title, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    public string Body
    {
        get => _body;
        set
        {
            if (!SetField(ref _body, value))
                return;

            OnPropertyChanged(nameof(CanSave));
            OnBodyChanged();
        }
    }

    private protected virtual void OnBodyChanged()
    {
    }

    /// <summary>
    /// The body as it is saved. A sheet that keeps images apart from the text
    /// puts them together here.
    /// </summary>
    internal virtual string WholeBody => Body;

    /// <summary>The tags as typed, on one line.</summary>
    public string Tags
    {
        get => _tags;
        set => SetField(ref _tags, value);
    }

    /// <summary>The paper it came from, if any.</summary>
    public SourcePickerViewModel Source { get; }

    /// <summary>
    /// False while images are being added, too: what stands for them in the
    /// body would come after the entry is saved.
    /// </summary>
    public bool CanSave => (!Entry.IsBlank(Title, WholeBody) || HasMoreThanWords) && !_isAddingImages;

    /// <summary>True when there is something to ask even without words.</summary>
    private protected virtual bool HasMoreThanWords => false;

    // Images. Each is kept as a file at once, and the body gets a line that
    // names it. The view knows where the cursor is, so it is given the line.

    /// <summary>Where they are, for the preview.</summary>
    public IAttachments Attachments { get; }

    /// <summary>Why an image could not be added or the words not be saved, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private protected set => SetField(ref _problem, value);
    }

    /// <summary>
    /// Asks for image files and keeps them. Returns what to write in the body,
    /// or null for nothing.
    /// </summary>
    public async Task<string?> ChooseImagesAsync() => await AddImagesAsync(await _files.ChooseImagesAsync());

    /// <summary>
    /// Keeps the images. Returns what to write in the body, or null for
    /// nothing.
    /// </summary>
    public virtual async Task<string?> AddImagesAsync(IReadOnlyList<NewImage> images)
    {
        ArgumentNullException.ThrowIfNull(images);

        var references = new List<string>();
        var problems = new List<string>();

        await WhileAddingAsync(async () =>
        {
            foreach (var image in images)
            {
                try
                {
                    await using var content = await image.OpenAsync();
                    if (await KeepAsync(content) is { } name)
                        references.Add(Formatting.ImageReference(image.Label, name, image.Hidden));
                    else
                        problems.Add($"{image.Label} is not an image Inse can show. "
                            + "It shows PNG, JPEG, GIF, WebP and BMP.");
                }
                catch (Exception e) when (OutsideFailure.Is(e))
                {
                    problems.Add($"{image.Label} couldn't be added. {e.Message}");
                }
            }
        });

        Problem = problems.Count == 0 ? null : string.Join('\n', problems);
        return references.Count == 0 ? null : string.Join('\n', references);
    }

    public bool CanTakeScreenshot => _panels.Screenshots is not null;

    /// <summary>
    /// Has the user take a picture of the screen, and keeps it. Returns what to
    /// write in the body, or null for nothing.
    /// </summary>
    public async Task<string?> TakeScreenshotAsync()
    {
        // The window is out of the way meanwhile, but a double click is fast.
        if (_panels.Screenshots is not { } screenshots || _isTakingScreenshot)
            return null;

        _isTakingScreenshot = true;
        Problem = null;
        try
        {
            return await screenshots.TakeAsync() is { } screenshot ? await AddImagesAsync([screenshot]) : null;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = "Inse can't take a screenshot here. Take one with your computer's own "
                + "screenshot key, and paste it with Ctrl+V.";
            return null;
        }
        finally
        {
            _isTakingScreenshot = false;
        }
    }

    /// <summary>
    /// Pasted text, where each image it names is now a file of its own: a file
    /// belongs to one entry only (DESIGN §7).
    /// </summary>
    public async Task<string> WithOwnImagesAsync(string pasted)
    {
        ArgumentNullException.ThrowIfNull(pasted);

        var newNames = new Dictionary<string, string>();
        await WhileAddingAsync(async () =>
        {
            foreach (var name in AttachmentName.In(pasted))
            {
                try
                {
                    await using var content = Attachments.Open(name);
                    if (content is not null && await KeepAsync(content) is { } newName)
                        newNames[name] = newName;
                }
                // The text is still pasted, and shows the image it names.
                catch (Exception e) when (OutsideFailure.Is(e))
                {
                }
            }
        });

        return AttachmentName.Replace(pasted, newNames);
    }

    // Hiding parts of a figure (DESIGN §9)

    /// <summary>
    /// The figure whose hidden parts are being marked, over the sheet, or null.
    /// </summary>
    public HidingViewModel? Hiding
    {
        get => _hiding;
        private protected set
        {
            if (SetField(ref _hiding, value))
                OnPropertyChanged(nameof(IsCoveredBySheet));
        }
    }

    /// <summary>Only an entry is reviewed, so a log post has nothing to hide.</summary>
    public bool CanHideParts => LogDay is null;

    public void StartHiding(ImagePart image)
    {
        ArgumentNullException.ThrowIfNull(image);

        Hiding = new HidingViewModel(
            image.Label, () => Attachments.Open(image.Name), image.Hidden,
            done: hidden =>
            {
                if (!hidden.SequenceEqual(image.Hidden))
                {
                    Title = Formatting.HideParts(Title, image.Name, hidden);
                    Body = Formatting.HideParts(Body, image.Name, hidden);
                    // It asks for them, so it goes where the question is.
                    if (hidden.Length > 0)
                        (Title, Body) = Formatting.MoveToQuestion(Title, Body, image.Name);
                }

                Hiding = null;
            },
            cancelled: () => Hiding = null);
    }

    // Drawn molecules (DESIGN §9)

    /// <summary>The molecule being looked for or put together, over the sheet, or null.</summary>
    public MoleculeViewModel? Molecule
    {
        get => _molecule;
        private set
        {
            if (SetField(ref _molecule, value))
                OnPropertyChanged(nameof(IsCoveredBySheet));
        }
    }

    /// <summary>Whether another sheet lies over this one, which then gets the keys.</summary>
    public bool IsCoveredBySheet => Hiding is not null || Molecule is not null || Graph is not null;

    /// <param name="write">Puts what stands for the molecule where the cursor is, which the view knows.</param>
    public void StartMolecule(Action<string> write)
    {
        ArgumentNullException.ThrowIfNull(write);

        Molecule = new MoleculeViewModel(
            done: (name, code) =>
            {
                Molecule = null;
                write(Formatting.MoleculeReference(name, code));
            },
            cancelled: () => Molecule = null);
    }

    /// <summary>The same for one that is there already. The new one takes its place.</summary>
    public void ChangeMolecule(MoleculePart part)
    {
        ArgumentNullException.ThrowIfNull(part);

        Molecule = new MoleculeViewModel(
            part,
            done: (name, code) =>
            {
                Molecule = null;
                var reference = Formatting.MoleculeReference(name, code);
                Title = Formatting.ChangeMolecule(Title, part.Code, reference);
                Body = Formatting.ChangeMolecule(Body, part.Code, reference);
            },
            cancelled: () => Molecule = null);
    }

    // Graphs (DESIGN §9)

    /// <summary>The graph being made, over the sheet, or null.</summary>
    public GraphViewModel? Graph
    {
        get => _graph;
        private set
        {
            if (SetField(ref _graph, value))
                OnPropertyChanged(nameof(IsCoveredBySheet));
        }
    }

    /// <param name="write">Puts what stands for the graph where the cursor is, which the view knows.</param>
    public void StartGraph(Action<string> write)
    {
        ArgumentNullException.ThrowIfNull(write);

        Graph = new GraphViewModel(
            done: graph =>
            {
                Graph = null;
                write(Formatting.GraphReference(graph));
            },
            cancelled: () => Graph = null);
    }

    /// <summary>The same for one that is there already. The new one takes its place.</summary>
    public void ChangeGraph(GraphPart part)
    {
        ArgumentNullException.ThrowIfNull(part);

        Graph = new GraphViewModel(
            GraphText.Read(part.Code),
            done: graph =>
            {
                Graph = null;
                var reference = Formatting.GraphReference(graph);
                Title = Formatting.ChangeGraph(Title, part.Code, reference);
                Body = Formatting.ChangeGraph(Body, part.Code, reference);
            },
            cancelled: () => Graph = null);
    }

    // On another thread: a photo from a slow stick must not freeze the window.
    private Task<string?> KeepAsync(Stream image) => Task.Run(() => Attachments.AddAsync(image));

    private async Task WhileAddingAsync(Func<Task> action)
    {
        SetAdding(true);
        try
        {
            await action();
        }
        finally
        {
            SetAdding(false);
        }
    }

    private void SetAdding(bool isAdding)
    {
        _isAddingImages = isAdding;
        OnPropertyChanged(nameof(CanSave));
    }

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    public abstract Task SaveAsync();

    /// <summary>
    /// Saves what the sheet made of its words. Returns false when they are not
    /// saved: the disk refused them, which the sheet then says, or a save is
    /// under way, as after a double click. The sheet lets go of its words only
    /// after true, since they are nowhere else (DESIGN §7).
    /// </summary>
    private protected async Task<bool> TrySaveAsync(Func<Task> save)
    {
        if (IsSaving)
            return false;

        IsSaving = true;
        try
        {
            await save();
            Problem = null;
            return true;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = OutsideFailure.NotSaved(e);
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    public abstract void Cancel();

    /// <summary>
    /// True when <see cref="Cancel"/> would throw away something typed. A new
    /// entry or post keeps its words instead.
    /// </summary>
    public virtual bool CancelLosesWords => false;
}
