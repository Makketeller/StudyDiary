// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

internal sealed class UnfinishedCaptureDto
{
    public string Title { get; set; } = "";

    /// <summary>As they were typed, on one line.</summary>
    public string TagsTyped { get; set; } = "";

    public string Body { get; set; } = "";

    public string LogBody { get; set; } = "";
}
