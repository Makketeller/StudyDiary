// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Domain.Tests.Entries;

public class TagShould
{
    [Theory]
    [InlineData("chemistry")]
    [InlineData("exam-january")]
    [InlineData("Bråk")]
    [InlineData("C#")]
    public void PreserveNameGivenToConstructor(string name) =>
        Assert.Equal(name, new Tag(name).Name);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("solid state")]
    [InlineData("solid\nstate")]
    [InlineData("chemistry,german")]
    [InlineData("#chemistry")]
    public void RejectANameThatCouldNotBeTypedAsOneTag(string name) =>
        Assert.Throws<ArgumentException>(() => new Tag(name));

    [Fact]
    public void RejectANullName() =>
        Assert.Throws<ArgumentNullException>(() => new Tag(null!));

    [Fact]
    public void RejectAnImpossibleNameViaWith()
    {
        var valid = new Tag("chemistry");

        Assert.Throws<ArgumentException>(() => valid with { Name = "solid state" });
    }

    [Fact]
    public void EqualATagThatDiffersOnlyInCapitals()
    {
        Assert.Equal(new Tag("DFT"), new Tag("dft"));
        Assert.Equal(new Tag("DFT").GetHashCode(), new Tag("dft").GetHashCode());
    }

    [Fact]
    public void NotEqualATagWithAnotherName() =>
        Assert.NotEqual(new Tag("chemistry"), new Tag("german"));
}
