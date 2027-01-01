// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudyDiary.Data;

/// <summary>
/// <c>settings.json</c> as it sits on disk. Every setting is optional, and a
/// key from another version is carried through a save rather than refused:
/// unlike the diary, nothing here is worth a lockout (DESIGN §7).
/// </summary>
internal sealed class SettingsDto
{
    public string? AutomaticBackupFolder { get; set; }

    public string? Theme { get; set; }

    /// <summary>Whether Puff, the bird, shows. It does until it is turned off.</summary>
    public bool? ShowsPuff { get; set; }

    /// <summary>What the bird wears, once something was chosen.</summary>
    public PuffsClothesDto? PuffsClothes { get; set; }

    /// <summary>Whether the bird dances at the end of a review. It does until that is turned off.</summary>
    public bool? PuffDances { get; set; }

    /// <summary>Whether there is confetti with it, in the same way.</summary>
    public bool? ThrowsConfetti { get; set; }

    /// <summary>How many entries a review serves at a time.</summary>
    public int? SessionSize { get; set; }

    /// <summary>How many of the newest recovery copies are kept.</summary>
    public int? RecoveryCopiesKept { get; set; }

    public WindowPlacementDto? Window { get; set; }

    /// <summary>How large each kind of text is shown, in percent, by its key.</summary>
    public Dictionary<string, int>? Zooms { get; set; }

    /// <summary>Where each paper was left, by its id.</summary>
    public Dictionary<Guid, ReadingPlaceDto>? ReadingPlaces { get; set; }

    /// <summary>
    /// The old days "Look back" has shown, each with the day it was last shown
    /// on.
    /// </summary>
    public Dictionary<DateOnly, DateOnly>? ShownDays { get; set; }

    /// <summary>True once the app has given quick capture its keys.</summary>
    public bool? HasSetCaptureKeys { get; set; }

    /// <summary>True once the user said yes or no to the app menu.</summary>
    public bool? HasAnsweredAppMenuOffer { get; set; }

    /// <summary>The folder the user chose for the app's own file. Null for the standard one.</summary>
    public string? ProgramFolder { get; set; }

    /// <summary>
    /// The newest version of the app that was in its folder, or has asked
    /// whether to go there.
    /// </summary>
    public string? VersionLastPlaced { get; set; }

    /// <summary>True once the first start's question has had an answer.</summary>
    public bool? HasBeenWelcomed { get; set; }

    /// <summary>Whether tips show. They do until they are turned off.</summary>
    public bool? ShowsTips { get; set; }

    /// <summary>The tips that have shown, by their keys.</summary>
    public HashSet<string>? SeenTips { get; set; }

    /// <summary>The chapters of the full guide left in the middle, each with its step, from 0.</summary>
    public Dictionary<string, int>? GuideSteps { get; set; }

    /// <summary>The chapters of the full guide that were finished.</summary>
    public HashSet<string>? FinishedChapters { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FromOtherVersions { get; set; }
}
