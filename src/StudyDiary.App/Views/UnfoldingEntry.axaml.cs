// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using StudyDiary.Data;

namespace StudyDiary.App.Views;

/// <summary>An entry as a line that unfolds where it stands.</summary>
public partial class UnfoldingEntry : UserControl
{
    public static readonly StyledProperty<IAttachments?> AttachmentsProperty =
        AvaloniaProperty.Register<UnfoldingEntry, IAttachments?>(nameof(Attachments));

    public UnfoldingEntry()
    {
        InitializeComponent();
    }

    /// <summary>Where the images in the entry are.</summary>
    public IAttachments? Attachments
    {
        get => GetValue(AttachmentsProperty);
        set => SetValue(AttachmentsProperty, value);
    }
}
