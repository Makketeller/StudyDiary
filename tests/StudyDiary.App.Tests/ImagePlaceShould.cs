// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

public sealed class ImagePlaceShould
{
    private const string Figure = "![a figure](0a1b2c3d4e5f.png \"hidden: 10 20 30 5, 1 2 3 4\")";
    private const string Text = "Look at " + Figure + " here";

    private static readonly int Open = Text.IndexOf('!');
    private static readonly int End = Open + Figure.Length;

    private static ImagePlace Only(string text) => Assert.Single(MarkdownReader.ImagesIn(text));

    [Fact]
    public void Say_what_the_image_is_called_and_where_it_stands()
    {
        var image = Only(Text);

        Assert.Equal("a figure", image.Label);
        Assert.Equal(Figure, Text[image.Open..image.End]);
        Assert.Equal(Figure.Length, image.Length);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData(" \"A caption\"", "")]
    [InlineData(" \"hidden: 10 20 30 5\"", "1 part hidden")]
    [InlineData(" \"hidden: 10 20 30 5, 1 2 3 4\"", "2 parts hidden")]
    public void Say_how_many_parts_are_hidden(string title, string expected) =>
        Assert.Equal(expected, Only($"![a figure](0a1b2c3d4e5f.png{title})").HiddenText);

    [Fact]
    public void Take_the_cursor_past_an_image_in_the_direction_it_goes()
    {
        ImagePlace[] images = [Only(Text)];

        for (var inside = Open + 1; inside < End; inside++)
        {
            Assert.Equal(End, ImagePlace.Outside(images, inside, from: Open));
            Assert.Equal(Open, ImagePlace.Outside(images, inside, from: End));
        }
    }

    [Fact]
    public void Leave_the_cursor_alone_everywhere_else()
    {
        ImagePlace[] images = [Only(Text)];

        for (var cursor = 0; cursor <= Text.Length; cursor++)
        {
            if (cursor <= Open || cursor >= End)
                Assert.Equal(cursor, ImagePlace.Outside(images, cursor, from: 0));
        }
    }
}
