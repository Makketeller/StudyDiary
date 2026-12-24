// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>Drawn molecules in the text of an entry.</summary>
public class MoleculeTextShould
{
    [Theory]
    [InlineData("C")]
    [InlineData("CC(=O)Oc1ccccc1C(=O)O")]
    [InlineData("C/C=C\\C")]
    [InlineData("N#Cc1ccccc1")]
    [InlineData("[Na+].[Cl-]")]
    [InlineData("C[C@@H](C(=O)O)N")]
    [InlineData("C1CC%12CC1CC%12")]
    [InlineData("[13CH4]")]
    [InlineData("CC(C)(C(C)(C)C)C")]
    public void KeepEveryCodeAsItWas(string code)
    {
        var text = $"Before {Formatting.MoleculeReference("It", code)} after";

        Assert.Equal(new MoleculePart(code, "It"), Assert.Single(MarkdownReader.Read(text).OfType<MoleculePart>()));
        Assert.Equal(code, Assert.Single(MarkdownReader.ImagesIn(text)).Name);
    }

    [Fact]
    public void KeepTheCodeOfEveryKnownMolecule()
    {
        var codes = KnownMolecule.All.Select(molecule => molecule.Code).ToList();
        var body = string.Join("\n\n", KnownMolecule.All.Select(
            molecule => Formatting.MoleculeReference(molecule.Name, molecule.Code)));

        var read = MarkdownReader.Read(body).OfType<MoleculePart>().ToList();

        Assert.Equal(codes, read.Select(part => part.Code));
        Assert.Equal(KnownMolecule.All.Select(molecule => molecule.Name), read.Select(part => part.Label));
    }

    [Fact]
    public void StandBetweenTheWordsAroundIt()
    {
        var parts = MarkdownReader.Read("What is ![Toluene](smiles:Cc1ccccc1) used for?");

        Assert.Collection(parts,
            part => Assert.IsType<ProsePart>(part),
            part => Assert.Equal(new MoleculePart("Cc1ccccc1", "Toluene"), part),
            part => Assert.IsType<ProsePart>(part));
    }

    [Fact]
    public void BeCalledAMoleculeWithoutALabel() =>
        Assert.Equal([new MoleculePart("CCO", "Molecule")], MarkdownReader.Read("![](smiles:CCO)"));

    [Theory]
    [InlineData("![nothing](smiles:)")]
    [InlineData("[a link](smiles:CCO)")]
    [InlineData("`![code](smiles:CCO)`")]
    public void BeNoMoleculeOtherwise(string text)
    {
        Assert.Empty(MarkdownReader.Read(text).OfType<MoleculePart>());
        Assert.Empty(MarkdownReader.ImagesIn(text));
    }

    [Fact]
    public void BeFoundByItsNameAndNotByItsCode()
    {
        var words = string.Concat(MarkdownReader.AllWords("What is ![Toluene](smiles:Cc1ccccc1)?").Select(piece => piece.Text));

        Assert.Contains("Toluene", words);
        Assert.DoesNotContain("ccccc", words);
    }

    // A list with the name in it would answer the question before it is asked.
    [Fact]
    public void StayOutOfTheListWhenThereAreWords() =>
        Assert.Equal(["What is this?"], Lines("What is this?\n![Toluene](smiles:Cc1ccccc1)"));

    [Fact]
    public void BeNamedInTheListWhenThereIsNothingElse() =>
        Assert.Equal(["Toluene"], Lines("![Toluene](smiles:Cc1ccccc1)"));

    [Fact]
    public void BeToldFromAnImage()
    {
        var places = MarkdownReader.ImagesIn("![a](0a1b2c3d4e5f.png) ![b](smiles:CCO)").ToList();

        Assert.Equal([false, true], places.Select(place => place.Kind == ImageKind.Molecule));
    }

    [Fact]
    public void BeChangedWhereverItStandsAndNothingElse()
    {
        var changed = Formatting.ChangeMolecule(
            "![A](smiles:CCO) and ![B](smiles:CC) and\n\n- ![C](smiles:CCO)", "CCO", "![New](smiles:CO)");

        Assert.Equal("![New](smiles:CO) and ![B](smiles:CC) and\n\n- ![New](smiles:CO)", changed);
    }

    private static IEnumerable<string> Lines(string body) =>
        MarkdownReader.Lines(body).Select(line => string.Concat(line.Select(piece => piece.Text)));
}
