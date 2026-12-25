// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class MoleculeBuildingShould
{
    private static readonly Molecule Benzene = MoleculeBuilding.Start(MoleculePiece.Benzene);

    private static Molecule Add(Molecule molecule, int atom, MoleculePiece piece)
    {
        var built = MoleculeBuilding.Add(molecule, atom, piece);
        Assert.Null(built.Problem);
        return built.Molecule!;
    }

    // Whatever is built is only right if Indigo reads the same from it.
    private static void AssertIs(string code, Molecule molecule)
    {
        Assert.Equal(MoleculeReader.CodeFor(code), MoleculeReader.CodeFor(molecule));
        Assert.Equal(MoleculeFormula.Of(MoleculeReader.Read(code).Molecule!), MoleculeFormula.Of(molecule));
    }

    [Fact]
    public void StartWithARingOrABond()
    {
        AssertIs("c1ccccc1", Benzene);
        AssertIs("C1CCCCC1", MoleculeBuilding.Start(MoleculePiece.SixRing));
        AssertIs("C1CCCC1", MoleculeBuilding.Start(MoleculePiece.FiveRing));
        AssertIs("CC", MoleculeBuilding.Start(MoleculePiece.Bond));
    }

    [Theory]
    [InlineData(MoleculePiece.Bond, "Cc1ccccc1")]
    [InlineData(MoleculePiece.Hydroxyl, "Oc1ccccc1")]
    [InlineData(MoleculePiece.Amine, "Nc1ccccc1")]
    [InlineData(MoleculePiece.Acid, "OC(=O)c1ccccc1")]
    [InlineData(MoleculePiece.Benzene, "c1ccccc1-c1ccccc1")]
    [InlineData(MoleculePiece.SixRing, "C1CCCCC1c1ccccc1")]
    [InlineData(MoleculePiece.FiveRing, "C1CCCC1c1ccccc1")]
    public void AddToARing(MoleculePiece piece, string code) => AssertIs(code, Add(Benzene, 0, piece));

    [Fact]
    public void AddDoubleBonds()
    {
        var ethane = MoleculeBuilding.Start(MoleculePiece.Bond);

        AssertIs("CC=C", Add(ethane, 1, MoleculePiece.DoubleBond));
        AssertIs("CC=O", Add(ethane, 1, MoleculePiece.Oxygen));
    }

    // Aspirin, as someone would click it.
    [Fact]
    public void GoOnFromWhatWasAdded()
    {
        var acid = Add(Benzene, 0, MoleculePiece.Acid);
        var withOxygen = Add(acid, 1, MoleculePiece.Hydroxyl);
        var oxygen = withOxygen.Atoms.Length - 1;
        var withCarbon = Add(withOxygen, oxygen, MoleculePiece.Bond);
        var withDouble = Add(withCarbon, oxygen + 1, MoleculePiece.Oxygen);

        AssertIs("CC(=O)Oc1ccccc1C(=O)O", Add(withDouble, oxygen + 1, MoleculePiece.Bond));
    }

    [Fact]
    public void RefuseMoreBondsThanAnAtomCanHave()
    {
        var toluene = Add(Benzene, 0, MoleculePiece.Bond);

        var again = MoleculeBuilding.Add(toluene, 0, MoleculePiece.Bond);
        Assert.Null(again.Molecule);
        Assert.Equal("This carbon has no room for another bond.", again.Problem);
        Assert.Equal("This carbon has no room for a double bond.", MoleculeBuilding.Add(Benzene, 0, MoleculePiece.Oxygen).Problem);
    }

    [Fact]
    public void BuildARingOnABond()
    {
        AssertIs("c1ccc2ccccc2c1", MoleculeBuilding.AddRing(Benzene, 0, MoleculePiece.Benzene).Molecule!);
        AssertIs("c1ccc2CCCc2c1", MoleculeBuilding.AddRing(Benzene, 0, MoleculePiece.FiveRing).Molecule!);
        AssertIs("C1CCC2CCCCC2C1", MoleculeBuilding.AddRing(
            MoleculeBuilding.Start(MoleculePiece.SixRing), 0, MoleculePiece.SixRing).Molecule!);
    }

    // The new ring lies on its bond, on the side where nothing is.
    [Fact]
    public void KeepTheNewRingOffTheOld()
    {
        var naphthalene = MoleculeBuilding.AddRing(Benzene, 0, MoleculePiece.Benzene);

        Assert.False(naphthalene.IsCrowded);
        Assert.Equal(10, naphthalene.Molecule!.Atoms.Length);
        Assert.All(naphthalene.Molecule.Bonds, bond => Assert.Equal(1, naphthalene.Molecule.Atoms[bond.From]
            .DistanceTo(naphthalene.Molecule.Atoms[bond.To].X, naphthalene.Molecule.Atoms[bond.To].Y), 0.001));
    }

    // The third ring closes over atoms both others have.
    [Fact]
    public void ShareAtomsWithEveryRingItMeets()
    {
        var naphthalene = MoleculeBuilding.AddRing(Benzene, 0, MoleculePiece.SixRing).Molecule!;
        var phenalene = Enumerable.Range(0, naphthalene.Bonds.Length)
            .Select(bond => MoleculeBuilding.AddRing(naphthalene, bond, MoleculePiece.SixRing).Molecule)
            .OfType<Molecule>().ToList();

        Assert.NotEmpty(phenalene);
        Assert.All(phenalene, molecule => Assert.NotNull(MoleculeReader.CodeFor(molecule)));
    }

    [Fact]
    public void ChangeAnAtomToAnotherElement()
    {
        AssertIs("c1ccncc1", MoleculeBuilding.Change(Benzene, 0, "N").Molecule!);
        AssertIs("Clc1ccccc1", MoleculeBuilding.Change(Add(Benzene, 0, MoleculePiece.Bond), 6, "Cl").Molecule!);
        AssertIs("CS", MoleculeBuilding.Change(MoleculeBuilding.Start(MoleculePiece.Bond), 0, "S").Molecule!);
        Assert.Equal("Oxygen can't have that many bonds.", MoleculeBuilding.Change(Benzene, 0, "O").Problem);
    }

    [Fact]
    public void GiveSulfurItsDoubleBonds()
    {
        var thiol = MoleculeBuilding.Change(MoleculeBuilding.Start(MoleculePiece.Bond), 0, "S").Molecule!;

        var acid = Add(Add(Add(thiol, 0, MoleculePiece.Hydroxyl), 0, MoleculePiece.Oxygen), 0, MoleculePiece.Oxygen);

        AssertIs("CS(=O)(=O)O", acid);
        Assert.NotNull(MoleculeBuilding.Add(acid, 0, MoleculePiece.Oxygen).Problem);
    }

    [Fact]
    public void ChangeABond()
    {
        var ethane = MoleculeBuilding.Start(MoleculePiece.Bond);

        AssertIs("C=C", MoleculeBuilding.ChangeBond(ethane, 0, 2).Molecule!);
        AssertIs("C#C", MoleculeBuilding.ChangeBond(ethane, 0, 3).Molecule!);
        AssertIs("CC", MoleculeBuilding.ChangeBond(MoleculeBuilding.ChangeBond(ethane, 0, 3).Molecule!, 0, 1).Molecule!);
        Assert.NotNull(MoleculeBuilding.ChangeBond(Add(Benzene, 0, MoleculePiece.Bond), 6, 2).Problem);
    }

    [Fact]
    public void TiltABondAndTurnItRound()
    {
        // Two carbons, of which the first also has an oxygen and a nitrogen.
        var molecule = Add(Add(MoleculeBuilding.Start(MoleculePiece.Bond), 0, MoleculePiece.Hydroxyl), 0, MoleculePiece.Amine);

        var front = MoleculeBuilding.Tilt(molecule, 0, BondSide.Front).Molecule!;
        Assert.Equal(new MoleculeBond(0, 1, 1, BondSide.Front), front.Bonds[0]);
        Assert.Contains("@", MoleculeReader.CodeFor(front), StringComparison.Ordinal);

        var back = MoleculeBuilding.Tilt(front, 0, BondSide.Back).Molecule!;
        Assert.Equal(new MoleculeBond(0, 1, 1, BondSide.Back), back.Bonds[0]);
        Assert.NotEqual(MoleculeReader.CodeFor(front), MoleculeReader.CodeFor(back));

        Assert.Equal(new MoleculeBond(1, 0, 1, BondSide.Front), MoleculeBuilding.Tilt(front, 0, BondSide.Front).Molecule!.Bonds[0]);
    }

    // Its thin end belongs at the atom with the neighbours, whichever way the
    // bond was made.
    [Fact]
    public void BeginAWedgeAtTheAtomWithMoreNeighbours()
    {
        var chain = Add(MoleculeBuilding.Start(MoleculePiece.Bond), 1, MoleculePiece.Hydroxyl);

        Assert.Equal(1, MoleculeBuilding.Tilt(chain, 0, BondSide.Front).Molecule!.Bonds[0].From);
    }

    [Fact]
    public void TakeAnAtomAwayWithItsBonds()
    {
        var toluene = Add(Benzene, 0, MoleculePiece.Bond);

        AssertIs("c1ccccc1", MoleculeBuilding.Remove(toluene, 6));
        // The bonds of the rest still point at the right atoms.
        AssertIs("CCC", MoleculeBuilding.Remove(Add(Add(MoleculeBuilding.Start(MoleculePiece.Bond), 1, MoleculePiece.Hydroxyl), 0, MoleculePiece.Bond), 2));
        Assert.True(MoleculeBuilding.Remove(new([new("C", 0, 0, 4)], []), 0).IsEmpty);
    }

    [Fact]
    public void TakeABondAwayAndLeaveItsAtoms()
    {
        AssertIs("C.C", MoleculeBuilding.RemoveBond(MoleculeBuilding.Start(MoleculePiece.Bond), 0));
    }

    [Fact]
    public void LeaveChargesAsTheyWere()
    {
        var choline = MoleculeReader.Read("C[N+](C)(C)CCO").Molecule!;
        var oxygen = Enumerable.Range(0, choline.Atoms.Length).Single(i => choline.Atoms[i].Element == "O");

        AssertIs("C[N+](C)(C)CCOC", Add(choline, oxygen, MoleculePiece.Bond));
    }

    [Fact]
    public void NoticeWhenThereIsNoRoomOnThePage()
    {
        // Something lies where the ring would go, on every side.
        var around = Enumerable.Range(0, 24).Select(i => new MoleculeAtom("O", 2 * Math.Cos(i * Math.PI / 12), 2 * Math.Sin(i * Math.PI / 12), 2));
        var crowded = new Molecule([new("C", 0, 0, 4), .. around], []);

        Assert.True(MoleculeBuilding.Add(crowded, 0, MoleculePiece.Benzene).IsCrowded);
    }

    // Many steps in a row, wherever there is room, never make what Indigo
    // cannot read.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void AlwaysMakeSomethingThatCanBe(int seed)
    {
        var random = new Random(seed);
        var pieces = Enum.GetValues<MoleculePiece>();
        var molecule = MoleculeBuilding.Start(pieces[random.Next(pieces.Length)]);
        for (var step = 0; step < 25; step++)
        {
            var built = random.Next(6) switch
            {
                0 when molecule.Bonds.Length > 0 => MoleculeBuilding.AddRing(molecule, random.Next(molecule.Bonds.Length), pieces[random.Next(6, 9)]),
                1 when molecule.Bonds.Length > 0 => MoleculeBuilding.ChangeBond(molecule, random.Next(molecule.Bonds.Length), random.Next(1, 4)),
                2 => MoleculeBuilding.Change(molecule, random.Next(molecule.Atoms.Length), MoleculeBuilding.Elements[random.Next(9)]),
                3 when molecule.Bonds.Length > 0 => MoleculeBuilding.Tilt(molecule, random.Next(molecule.Bonds.Length), BondSide.Front),
                _ => MoleculeBuilding.Add(molecule, random.Next(molecule.Atoms.Length), pieces[random.Next(pieces.Length)]),
            };
            Assert.True(built.Molecule is null != built.Problem is null);
            molecule = built.Molecule ?? molecule;

            var reading = MoleculeReader.Arrange(molecule);
            Assert.Null(reading.Problem);
            Assert.Equal(MoleculeFormula.Of(molecule), MoleculeFormula.Of(reading.Molecule!));
        }
    }

    // Clicking the drawing

    [Theory]
    [InlineData(0.1, 0.1, 0, null)]
    [InlineData(1, -0.1, 1, null)]
    [InlineData(0.5, 0.1, null, 0)]
    [InlineData(1.05, 0.5, null, 1)]
    [InlineData(0.5, 0.6, null, null)]
    [InlineData(-0.5, 0, null, null)]
    public void BeClickedAtTheNearestAtomOrElseTheNearestBond(double x, double y, int? atom, int? bond)
    {
        var molecule = new Molecule(
            [new("C", 0, 0), new("C", 1, 0), new("O", 1, 1)],
            [new(0, 1), new(1, 2)]);

        Assert.Equal((atom, bond), molecule.NearestTo(x, y, atomReach: 0.3, bondReach: 0.2));
    }
}
