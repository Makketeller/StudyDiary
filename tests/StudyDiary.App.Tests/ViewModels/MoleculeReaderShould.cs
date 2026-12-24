// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class MoleculeReaderShould
{
    private static Molecule Read(string code)
    {
        var reading = MoleculeReader.Read(code);
        Assert.Null(reading.Problem);
        return reading.Molecule!;
    }

    // What an entry is promised to draw. A new version of the library that
    // cannot must fail here (DESIGN §9).
    [Theory]
    [InlineData("C1=CC=CC=C1", "C6H6")]
    [InlineData("c1ccccc1", "C6H6")]
    [InlineData("CN1C=NC2=C1C(=O)N(C)C(=O)N2C", "C8H10N4O2")]
    [InlineData("Cn1cnc2n(C)c(=O)n(C)c(=O)c12", "C8H10N4O2")]
    [InlineData("CC(=O)OC1=CC=CC=C1C(=O)O", "C9H8O4")]
    [InlineData("O", "H2O")]
    [InlineData("C#N", "CHN")]
    [InlineData("OS(=O)(=O)O", "H2SO4")]
    [InlineData("[NH4+]", "NH4+")]
    [InlineData("[O-]S(=O)(=O)[O-]", "SO42−")]
    [InlineData("C%12CC%12", "C3H6")]
    [InlineData("[2H]C([2H])([2H])[2H]", "CH4")]
    public void ReadAMolecule(string code, string formula)
    {
        var molecule = Read(code);

        if (code.Contains("2H", StringComparison.Ordinal))
            Assert.Equal(4, molecule.Atoms.Count(atom => atom.Mass == 2));
        else
            Assert.Equal(formula, MoleculeFormula.Of(molecule));
    }

    [Fact]
    public void PlaceTheDoubleBondsOfARing()
    {
        var benzene = Read("c1ccccc1");

        Assert.Equal(3, benzene.Bonds.Count(bond => bond.Order == 1));
        Assert.Equal(3, benzene.Bonds.Count(bond => bond.Order == 2));
        Assert.All(benzene.Atoms, atom => Assert.Equal(1, atom.Hydrogens));
    }

    [Fact]
    public void KeepAtomsABondApart()
    {
        var aspirin = Read("CC(=O)OC1=CC=CC=C1C(=O)O");

        Assert.All(aspirin.Bonds, bond => Assert.InRange(LengthOf(aspirin, bond), 0.95, 1.05));

        static double LengthOf(Molecule molecule, MoleculeBond bond) =>
            molecule.Atoms[bond.From].DistanceTo(molecule.Atoms[bond.To].X, molecule.Atoms[bond.To].Y);
    }

    [Fact]
    public void SayWhichBondsReachOutOfThePage()
    {
        Assert.Contains(Read("C[C@H](N)C(=O)O").Bonds, bond => bond.Side != BondSide.Flat);
        Assert.DoesNotContain(Read("CC(N)C(=O)O").Bonds, bond => bond.Side != BondSide.Flat);
    }

    [Fact]
    public void ReadChargesAndLoneElectrons()
    {
        Assert.Equal(1, Read("C[N+](C)(C)C").Atoms.Single(atom => atom.Element == "N").Charge);
        Assert.Equal(1, Read("C[CH2]").Atoms.Single(atom => atom.Unpaired > 0).Unpaired);
    }

    [Theory]
    [InlineData("", "no code")]
    [InlineData("c1ccc", "A ring in it is not closed.")]
    [InlineData("CC(=O", "bracket")]
    [InlineData("CC(C)(C)(C)C", "An atom of C has 5 bonds")]
    [InlineData("c1cccc1", "double bonds")]
    [InlineData("caffeine", "not a SMILES code")]
    [InlineData("C C", "no spaces")]
    [InlineData("InChI=1S/CH4/h1H4", "InChI")]
    [InlineData("*CC", "leaves open")]
    public void SayWhatIsWrong(string code, string reason)
    {
        var reading = MoleculeReader.Read(code);

        Assert.Null(reading.Molecule);
        Assert.Contains(reason, reading.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void RefuseWhatIsTooLarge()
    {
        Assert.Equal("This molecule is too large to draw.", MoleculeReader.Read(new string('C', 201)).Problem);
        Assert.Equal("This molecule is too large to draw.", MoleculeReader.Read(new string('C', 100_000)).Problem);
    }

    [Fact]
    public void GiveOneMoleculeOneCode()
    {
        var code = MoleculeReader.CodeFor("CC(=O)OC1=CC=CC=C1C(=O)O");

        Assert.NotNull(code);
        Assert.Equal(code, MoleculeReader.CodeFor("O=C(O)c1ccccc1OC(C)=O"));
        Assert.NotEqual(code, MoleculeReader.CodeFor("O=C(O)c1ccccc1O"));
        Assert.Null(MoleculeReader.CodeFor("not one"));
    }

    // The way a drawing becomes the text in an entry, and back.
    [Theory]
    [InlineData("Cn1cnc2n(C)c(=O)n(C)c(=O)c12")]
    [InlineData("C[C@H](N)C(=O)O")]
    [InlineData("C[C@@H](N)C(=O)O")]
    [InlineData("C/C=C/C")]
    [InlineData(@"C/C=C\C")]
    [InlineData("C[N+](C)(C)CCO")]
    [InlineData("[Na+].[Cl-]")]
    [InlineData("[13CH4]")]
    [InlineData("C[CH2]")]
    [InlineData("CC1(C)CCCC(C)(C)N1[O]")]
    [InlineData("[SiH4]")]
    [InlineData("O=[N+]([O-])c1ccccc1")]
    [InlineData("OS(=O)(=O)O")]
    [InlineData("[C-]#[O+]")]
    public void WriteTheCodeOfWhatItDrew(string code)
    {
        Assert.Equal(MoleculeReader.CodeFor(code), MoleculeReader.CodeFor(Read(code)));
    }

    [Fact]
    public void ArrangeAtomsAnewAndKeepTheirNumbers()
    {
        // On top of each other, as when there was no room.
        var squeezed = new Molecule(
            [new("C", 0, 0, 3), new("C", 0.1, 0, 2), new("O", 0.1, 0.1, 1)], [new(0, 1), new(1, 2)]);

        var arranged = MoleculeReader.Arrange(squeezed).Molecule!;

        Assert.Equal(["C", "C", "O"], arranged.Atoms.Select(atom => atom.Element));
        Assert.InRange(arranged.Atoms[0].DistanceTo(arranged.Atoms[1].X, arranged.Atoms[1].Y), 0.95, 1.05);
    }

    [Fact]
    public void AnswerOnManyThreadsAtOnce()
    {
        Parallel.For(0, 200, _ => Assert.Equal("C6H6", MoleculeFormula.Of(Read("c1ccccc1"))));
    }

    [Fact]
    public void WriteNumbersTheSameInEveryLanguage()
    {
        OneAtATimeInSwedish(() => Assert.Equal(MoleculeReader.CodeFor("CCO"), MoleculeReader.CodeFor(Read("CCO"))));

        static void OneAtATimeInSwedish(Action action)
        {
            var usual = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new("sv-SE");
            try
            {
                action();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = usual;
            }
        }
    }
}
