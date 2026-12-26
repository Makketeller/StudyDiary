// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

public partial class CaptureSheetView : UserControl
{
    public CaptureSheetView()
    {
        InitializeComponent();
        ImagePasting.AddTo(QuestionBox);
        ImagePasting.AddTo(BodyBox);
        ImagePasting.TakeDropsOn(this, QuestionBox, BodyBox);
    }

    /// <summary>Puts the keyboard where the writing goes on: after what is there.</summary>
    public void Start()
    {
        var box = DataContext is CaptureSheetViewModel { LogDay: null, Title: "", Body: "" } ? QuestionBox : BodyBox;
        box.CaretIndex = box.Text?.Length ?? 0;
        FocusOnce.Shown(box);
    }
}
