// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;

namespace StudyDiary.App.Views;

public partial class WardrobeView : UserControl
{
    public WardrobeView()
    {
        InitializeComponent();
        PassingArrows.AddTo(AnyTimeList);
        PassingArrows.AddTo(ForADayList);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        var list = AnyTimeList.SelectedIndex >= 0 ? AnyTimeList : ForADayList;
        FocusOnce.Shown(() => list.ContainerFromIndex(list.SelectedIndex));
    }
}
