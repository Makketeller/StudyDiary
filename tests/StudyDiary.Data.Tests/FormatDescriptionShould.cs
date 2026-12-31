// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json.Serialization.Metadata;

namespace StudyDiary.Data.Tests;

/// <summary>
/// The written description of the files (FORMAT.md) has to keep up with the
/// files themselves.
/// </summary>
public class FormatDescriptionShould
{
    private static readonly string Description =
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FORMAT.md"));

    // Every type whose keys reach a file. The generated context knows the
    // keys as they are written.
    public static TheoryData<string> Keys()
    {
        JsonTypeInfo[] types =
        [
            StudyDiaryJson.Context.ProfileDto,
            StudyDiaryJson.Context.PayloadDto,
            StudyDiaryJson.Context.EntryDto,
            StudyDiaryJson.Context.DayLogDto,
            StudyDiaryJson.Context.PaperDto,
            StudyDiaryJson.Context.PdfFileDto,
            StudyDiaryJson.Context.SourceDto,
            StudyDiaryJson.Context.ReviewStateDto,
            StudyDiaryJson.Context.ReviewRecordDto,
            StudyDiaryJson.Context.SettingsDto,
            StudyDiaryJson.Context.WindowPlacementDto,
            StudyDiaryJson.Context.PuffsClothesDto,
            StudyDiaryJson.Context.PaperTextDto,
            StudyDiaryJson.Context.CapturedDto,
            StudyDiaryJson.Context.UnfinishedCaptureDto,
        ];

        return new(types
            .SelectMany(type => type.Properties)
            .Where(property => !property.IsExtensionData)
            .Select(property => property.Name)
            .Distinct());
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void NameEveryKey(string key) => Assert.Contains($"| `{key}` |", Description);

    [Fact]
    public void DescribeTheFormatThisVersionWrites() =>
        Assert.Contains(
            $"Describes `schemaVersion` {JsonEntryStore.CurrentSchemaVersion}.", Description);
}
