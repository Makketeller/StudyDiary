// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.Tests;

public class OtherProgramsShould
{
    // What a shell would read as more than text: it cuts an address at some of
    // these signs and fills in others.
    [Theory]
    [InlineData("https://en.wikipedia.org/wiki/Spin_(physics)")]
    [InlineData("https://example.org/?a=1&b=2;c='3'")]
    [InlineData("https://example.org/$HOME/`id`/$(id)")]
    public void GiveAnAddressToTheBrowserAsItIs(string address)
    {
        var opener = OtherPrograms.OpenerOf(address);

        Assert.Equal("xdg-open", opener.FileName);
        Assert.Equal([address], opener.ArgumentList);
        Assert.Empty(opener.Arguments);
        Assert.False(opener.UseShellExecute);
    }
}
