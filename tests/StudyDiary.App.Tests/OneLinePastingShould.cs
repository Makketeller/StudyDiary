// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class OneLinePastingShould
{
    [Theory]
    [InlineData("\nsuperconductor", "superconductor")]
    [InlineData("\r\n\r\nsuperconductor\r\n", "superconductor")]
    [InlineData("lab\nsolid-state\n\nexam", "lab solid-state exam")]
    [InlineData("  lab\v  exam", "lab exam")]
    public void PutEveryLineAfterTheOneBefore(string copied, string pasted) =>
        Assert.Equal(pasted, OneLinePasting.InOneLine(copied));

    [Theory]
    [InlineData(" lab  exam ")]
    [InlineData("superconductor")]
    public void LeaveASingleLineAsItIs(string copied) =>
        Assert.Equal(copied, OneLinePasting.InOneLine(copied));

    [Fact]
    public void PasteNothingWhenOnlyLineBreaksWereCopied() =>
        Assert.Equal("", OneLinePasting.InOneLine("\r\n\n"));
}
