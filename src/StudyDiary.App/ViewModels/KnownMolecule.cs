// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A molecule the app knows by name. The list is a file, with where it is from
/// and its licence at its top, so finding one needs no network.
/// </summary>
/// <param name="Code">Its SMILES code, as <see cref="MoleculeReader.CodeFor(Molecule)"/> writes it.</param>
public sealed record KnownMolecule(string Name, IReadOnlyList<string> OtherNames, string Code)
{
    private static readonly Lazy<IReadOnlyList<KnownMolecule>> LazyAll = new(() =>
    {
        using var file = typeof(KnownMolecule).Assembly.GetManifestResourceStream("molecules.txt")!;
        using var reader = new StreamReader(file);

        var known = new List<KnownMolecule>();
        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith('#') && line.Split('\t') is [var name, var others, var code])
                known.Add(new(name, others.Split(", ", StringSplitOptions.RemoveEmptyEntries), code));
        }

        return known;
    });

    private static readonly Lazy<IReadOnlyDictionary<string, KnownMolecule>> ByCode =
        new(() => All.ToDictionary(known => known.Code));

    public static IReadOnlyList<KnownMolecule> All => LazyAll.Value;

    /// <summary>The one with this code, or null.</summary>
    public static KnownMolecule? WithCode(string? code) =>
        code is null ? null : ByCode.Value.GetValueOrDefault(code);

    /// <summary>
    /// Those that go by the name, or by one that begins so, best first. Spaces
    /// and hyphens don't matter, since few know where chemistry puts them.
    /// </summary>
    public static IReadOnlyList<FoundMolecule> Find(string words, int most)
    {
        ArgumentNullException.ThrowIfNull(words);

        var typed = Plain(words);
        if (typed.Length == 0)
            return [];

        return [.. All.Select(known => known.Match(typed)).OfType<(FoundMolecule Found, int Distance)>()
            .OrderBy(match => match.Distance)
            .ThenBy(match => match.Found.Molecule.Name.Length)
            .Take(most)
            .Select(match => match.Found)];
    }

    private (FoundMolecule, int)? Match(string typed)
    {
        if (Distance(Name, typed) is { } own)
            return (new(this, null), own);

        // Its own names come before others that are as near.
        var best = OtherNames.Select(name => (Name: name, Distance: Distance(name, typed)))
            .Where(other => other.Distance is not null).OrderBy(other => other.Distance).FirstOrDefault();
        return best.Distance is { } distance ? (new(this, best.Name), distance + 1) : null;
    }

    // 0 for the very name, then one that begins so, then one with a word in it
    // that does, such as "glucose" in "beta-D-Glucose". Even numbers, so that
    // another name comes between.
    private static int? Distance(string name, string typed)
    {
        var plain = Plain(name);
        return plain == typed ? 0
            : plain.StartsWith(typed, StringComparison.Ordinal) ? 2
            : WordsOf(name).Skip(1).Any(rest => rest.StartsWith(typed, StringComparison.Ordinal)) ? 4
            : null;
    }

    // The name from each of its words on.
    private static IEnumerable<string> WordsOf(string name) =>
        Enumerable.Range(0, name.Length)
            .Where(i => char.IsLetterOrDigit(name[i]) && (i == 0 || !char.IsLetterOrDigit(name[i - 1])))
            .Select(i => Plain(name[i..]));

    private static string Plain(string name) =>
        string.Concat(name.Where(char.IsLetterOrDigit)).ToLowerInvariant();
}

/// <param name="ByName">The other name it was found by, or null when it was its own.</param>
public sealed record FoundMolecule(KnownMolecule Molecule, string? ByName);
