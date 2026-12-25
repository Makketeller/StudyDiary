// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>Writing an entry about a passage, beside its page.</summary>
public partial class PassageEntryView : UserControl
{
    // Twice the panel's width, for a screen that draws at double size.
    private const int GreatestWidth = 640;

    private PassageEntryViewModel? _writing;
    private ShownImage? _shown;

    public PassageEntryView()
    {
        InitializeComponent();
        SaveKeys.AddTo(this, SaveButton);
    }

    /// <summary>Puts the cursor in the question.</summary>
    internal void Begin() => FocusOnce.Shown(QuestionBox);

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_writing is not null)
            _writing.PropertyChanged -= OnWritingChanged;

        _writing = DataContext as PassageEntryViewModel;
        if (_writing is not null)
            _writing.PropertyChanged += OnWritingChanged;
        ShowPicture();
    }

    private void OnWritingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PassageEntryViewModel.Picture))
            ShowPicture();
        else if (e.PropertyName is nameof(PassageEntryViewModel.Hidden))
            ShowHidden();
        // The figure lay over it all, and took the keyboard with it.
        else if (e.PropertyName is nameof(PassageEntryViewModel.Hiding) && _writing is { Hiding: null, HasPassage: true })
            FocusOnce.Shown(HideButton, NavigationMethod.Tab);
    }

    private void ShowHidden()
    {
        Picture.Hidden = _writing?.Hidden ?? [];
        HideButton.Content = Picture.Hidden.Length == 0 ? "Hide parts" : "Change hidden parts";
    }

    private void ShowPicture()
    {
        var old = _shown;
        var image = _writing?.Picture is { } picture
            ? ImageReader.Read(new MemoryStream(picture), GreatestWidth)
            : null;
        Picture.Show(image, _writing?.SourceText ?? "");
        ShowHidden();
        _shown = image;
        old?.Bitmap.Dispose();
    }
}
