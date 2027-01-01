// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What a guide can point at, or leave to be used. The views say which of their controls is which
/// (ARCHITECTURE).
/// </summary>
public enum GuideTarget
{
    // The menu
    NewEntry,
    QuickCapture,
    Review,
    FreePractice,
    Diary,
    DailyLog,
    Papers,
    LookBack,
    Search,
    YourData,
    Tags,

    // Writing
    EntryText,
    Toolbar,
    Bold,
    Code,
    Image,
    Screenshot,
    Symbols,
    SymbolPanel,
    DrawSymbol,
    Graph,
    Constants,
    ConstantPanel,
    Molecule,
    EntryTags,
    PutInText,
    Save,
    Cancel,

    // A review
    Question,
    Reveal,
    Answer,
    Undo,

    // The pages
    Edit,
    FilterMenu,
    LogWrite,
    LogRead,
    SearchWords,
    AddPaper,
    PaperList,
    ReadPaper,
    LeaveReader,
    PassagePicture,
    BackupFolder,
    EarlierCopy,
    LostEntries,
    TextFiles,
    Folders,
}
