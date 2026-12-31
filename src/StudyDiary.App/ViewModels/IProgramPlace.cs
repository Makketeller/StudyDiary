// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The folder that Inse's own file is in (DESIGN §10). An interface, so view
/// models can be tested without a program to move.
/// </summary>
public interface IProgramPlace
{
    /// <summary>The program's file, with its folder.</summary>
    string Program { get; }

    /// <summary>Which version this is, such as "1.1.0".</summary>
    string Version { get; }

    /// <summary>The folder it goes to unless another is chosen.</summary>
    string StandardFolder { get; }

    /// <summary>The folder that was chosen, or the standard one.</summary>
    string UsualFolder { get; }

    /// <summary>
    /// True when this version was started from somewhere else than the usual
    /// folder, and has not asked about it before.
    /// </summary>
    bool IsToBeOffered { get; }

    bool IsIn(string folder);

    /// <summary>Whether something of the program's name is there already.</summary>
    bool IsTakenIn(string folder);

    /// <summary>Remembers that this version has asked, whatever the answer was.</summary>
    Task RememberAnswerAsync();

    /// <summary>
    /// Puts the program there, in place of an older one, and starts it. The
    /// new one waits for this one to close, and deletes this one's file.
    /// </summary>
    /// <exception cref="IOException">The system said no. Nothing has changed.</exception>
    /// <exception cref="UnauthorizedAccessException">The system said no. Nothing has changed.</exception>
    Task MoveToAsync(string folder);

    /// <summary>Closes this one, once <see cref="MoveToAsync"/> is done.</summary>
    void Close();
}
