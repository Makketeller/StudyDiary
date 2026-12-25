// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.RegularExpressions;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class KnownMoleculeShould
{
    private static List<string> Find(string words) => [.. KnownMolecule.Find(words, 6).Select(found => found.Molecule.Name)];

    // Also what lets the app say the name of a molecule put together by hand:
    // it looks for the very code Indigo writes. A new Indigo may write others.
    [Fact]
    public void HaveTheOneCodeForEach()
    {
        Assert.Empty(KnownMolecule.All.Where(known => MoleculeReader.CodeFor(known.Code) != known.Code).Select(known => known.Name));
    }

    [Fact]
    public void HaveEachNameOnce()
    {
        Assert.True(KnownMolecule.All.Count > 1000);
        Assert.Empty(KnownMolecule.All.GroupBy(known => known.Name.ToLowerInvariant()).Where(same => same.Count() > 1).Select(same => same.Key));
    }

    // The list the names come from had hexane one hydrogen short, and three more like it. Such an atom
    // stands in square brackets without a charge or a turn. Only TEMPO is meant to have one.
    [Fact]
    public void LackNoHydrogen()
    {
        Assert.Equal(["TEMPO"], KnownMolecule.All.Where(known => Regex.IsMatch(known.Code, @"\[[CNOS]H?\d?\]")).Select(known => known.Name));
    }

    [Theory]
    [InlineData("Water", "H2O")]
    [InlineData("Butane", "C4H10")]
    [InlineData("Hexane", "C6H14")]
    [InlineData("D-Fructose", "C6H12O6")]
    [InlineData("Guanosine", "C10H13N5O5")]
    [InlineData("Trypan blue", "C34H24N6Na4O14S4")]
    [InlineData("Benzene", "C6H6")]
    [InlineData("Caffeine", "C8H10N4O2")]
    [InlineData("Aspirin", "C9H8O4")]
    [InlineData("D-Glucose", "C6H12O6")]
    [InlineData("Cholesterol", "C27H46O")]
    [InlineData("Adenosine triphosphate", "C10H16N5O13P3")]
    [InlineData("Penicillin G", "C16H18N2O4S")]
    [InlineData("Dopamine", "C8H11NO2")]
    [InlineData("Morphine", "C17H19NO3")]
    [InlineData("Monosodium glutamate", "C5H8NNaO4")]
    [InlineData("RDX", "C3H6N6O6")]
    [InlineData("PETN", "C5H8N4O12")]
    [InlineData("5CB", "C18H19N")]
    public void HaveTheRightFormula(string name, string formula)
    {
        var known = KnownMolecule.All.Single(known => known.Name == name);

        Assert.Equal(formula, MoleculeFormula.Of(MoleculeReader.Read(known.Code).Molecule!));
    }

    [Theory]
    [InlineData("caffeine", "Caffeine")]
    [InlineData("CAFF", "Caffeine")]
    [InlineData("glucose", "D-Glucose")]
    [InlineData("ethanoic acid", "Acetic acid")]
    [InlineData("vitamin c", "Ascorbic acid")]
    [InlineData("acetaminophen", "Paracetamol")]
    [InlineData("acetylsalicylic acid", "Aspirin")]
    [InlineData("dmso", "Dimethyl sulfoxide")]
    [InlineData("adrenaline", "Epinephrine")]
    public void BeFoundByItsNameOrAnother(string words, string name) => Assert.Contains(name, Find(words));

    // Names the list gave to the wrong molecule: isoborneol is the mirror of borneol at one atom, and kantrex is kanamycin.
    [Theory]
    [InlineData("isoborneol", "Borneol")]
    [InlineData("kantrex", "Streptomycin")]
    [InlineData("polyethylene", "Ethylene")]
    [InlineData("diazirine", "Diazomethane")]
    public void NotBeFoundByTheNameOfAnother(string words, string name) => Assert.DoesNotContain(name, Find(words));

    [Fact]
    public void ComeFirstByItsVeryName()
    {
        Assert.Equal("Benzene", Find("benzene")[0]);
        Assert.Equal("Methane", Find("methane")[0]);
        Assert.Equal("Phenol", Find("phenol")[0]);
    }

    [Fact]
    public void BeFoundWithoutTheHyphens()
    {
        Assert.Equal("2-Naphthol", Find("2 naphthol")[0]);
        Assert.Contains("L-Alanine", Find("alanine"));
    }

    [Fact]
    public void SayByWhichOtherNameItWasFound()
    {
        Assert.Null(KnownMolecule.Find("aspirin", 6)[0].ByName);
        Assert.Equal("vitamin c", KnownMolecule.Find("vitamin c", 6)[0].ByName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  -")]
    [InlineData("xyzzy")]
    public void FindNothingForNothing(string words) => Assert.Empty(Find(words));

    [Fact]
    public void BeRecognisedByItsCode()
    {
        Assert.Equal("Toluene", KnownMolecule.WithCode(MoleculeReader.CodeFor("CC1=CC=CC=C1"))?.Name);
        Assert.Null(KnownMolecule.WithCode("CCCCCCCCCCCCCCCCCCCCCCCCCCCCCC"));
        Assert.Null(KnownMolecule.WithCode(null));
    }
}
