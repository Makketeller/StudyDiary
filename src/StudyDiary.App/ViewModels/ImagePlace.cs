// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Where something stands in a text that a text box shows as a tag: one of the
/// diary's images, a drawn molecule, a graph or a constant.
/// </summary>
/// <param name="Name">The attachment's name, or the code of what is drawn.</param>
/// <param name="Label">What the user knows the image by.</param>
/// <param name="Open">Where it begins.</param>
/// <param name="AfterName">Right after its name, where a title can begin.</param>
/// <param name="Close">The bracket that ends it.</param>
public readonly record struct ImagePlace(
    string Name, string Label, ImmutableArray<HiddenPart> Hidden, int Open, int AfterName, int Close)
{
    public ImageKind Kind { get; init; }

    /// <summary>Where the text goes on.</summary>
    public int End => Close + 1;

    public int Length => End - Open;

    /// <summary>What a text box shows of how many parts are hidden, or nothing.</summary>
    public string HiddenText => Hidden.Length switch
    {
        0 => "",
        1 => "1 part hidden",
        var count => $"{count} parts hidden",
    };

    /// <summary>
    /// The nearest place for the cursor that is not inside an image, going on
    /// in the direction it came from. An image is one thing in a text box:
    /// passed in one step and deleted whole.
    /// </summary>
    public static int Outside(IEnumerable<ImagePlace> images, int cursor, int from)
    {
        foreach (var image in images)
        {
            if (cursor > image.Open && cursor < image.End)
                return cursor < from ? image.Open : image.End;
        }

        return cursor;
    }
}

/// <summary>What a tag in a text stands for.</summary>
public enum ImageKind
{
    /// <summary>One of the diary's own files.</summary>
    Picture,
    Molecule,
    Graph,
    Constant,
}
