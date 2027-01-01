// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Threading;

namespace StudyDiary.App.Views;

public partial class FilterView : UserControl
{
    public FilterView()
    {
        InitializeComponent();
        DiaryKeys.Tell(UnfoldButton, "Tags and dates", DiaryKeys.Filter);
        TagFinding.List = TagList;
        // The tags are last, and what is found would be under the edge. Once
        // the box itself has been brought into view, which is all Avalonia does.
        TagFinding.GotFocus += (_, _) => Dispatcher.UIThread.Post(TagsPart.BringIntoView, DispatcherPriority.Background);
    }
}
