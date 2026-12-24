// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class MoleculeDrawingShould
{
    private static MoleculeDrawing Draw(string code) => new(MoleculeReader.Read(code).Molecule!);

    private static string LettersIn(MoleculeDrawing drawing) =>
        string.Join(' ', drawing.Letters.Select(letters => letters.Text).Order(StringComparer.Ordinal));

    [Fact]
    public void ShowCarbonOnlyAsACorner()
    {
        var benzene = Draw("c1ccccc1");

        Assert.Empty(benzene.Letters);
        // Six sides, and the second line of three of them.
        Assert.Equal(9, benzene.Lines.Count);
    }

    [Theory]
    [InlineData("C", "4 C H")]
    [InlineData("O", "2 H O")]
    [InlineData("CCO", "H O")]
    [InlineData("CN", "2 H N")]
    [InlineData("C[N+](C)(C)C", "+ N")]
    [InlineData("[O-]S(=O)(=O)[O-]", "O O O O S − −")]
    [InlineData("[Ca+2]", "2+ Ca")]
    [InlineData("[13CH4]", "13 4 C H")]
    [InlineData("C[CH2]", "2 C H •")]
    public void WriteTheLettersOfTheRest(string code, string letters) => Assert.Equal(letters, LettersIn(Draw(code)));

    [Fact]
    public void PutHydrogensWhereThereAreNoBonds()
    {
        // The oxygen at the left end has its bond on its right.
        var glycol = new MoleculeDrawing(new(
            [new("O", 0, 0, 1), new("C", 1, 0, 2), new("O", 2, 0, 1)], [new(0, 1), new(1, 2)]));
        var hydrogens = glycol.Letters.Where(letters => letters.Text == "H").Select(letters => letters.X).Order().ToList();

        Assert.True(hydrogens[0] < 0);
        Assert.True(hydrogens[1] > 2);

        // In a ring there is room only over or under it.
        var ring = new MoleculeDrawing(new(
            [new("N", 0, 0, 1), new("C", 1, 0.5, 2), new("C", -1, 0.5, 2)], [new(0, 1), new(0, 2)]));
        Assert.True(ring.Letters.Single(letters => letters.Text == "H").Y < -0.3);
    }

    [Fact]
    public void WriteWaterAndMethaneAsEveryoneDoes()
    {
        Assert.Equal("H2O", Reading("O"));
        Assert.Equal("CH4", Reading("C"));
        Assert.Equal("NH3", Reading("N"));

        static string Reading(string code) => string.Concat(Draw(code).Letters.OrderBy(letters => letters.X).Select(letters => letters.Text));
    }

    [Fact]
    public void EndLinesBeforeTheLetters()
    {
        var line = Assert.Single(new MoleculeDrawing(new([new("C", 0, 0, 3), new("O", 1, 0, 1)], [new(0, 1)])).Lines);

        Assert.Equal(0, line.X1, 0.001);
        Assert.InRange(line.X2, 0.7, 0.85);
    }

    // Lines through letters are what makes a drawing hard to read.
    [Theory]
    [InlineData("Cn1cnc2n(C)c(=O)n(C)c(=O)c12")]
    [InlineData("O=c1cc[nH]c(=O)[nH]1")]
    [InlineData("OS(=O)(=O)O")]
    [InlineData("NC(=N)N")]
    [InlineData("ClC(Cl)(Cl)Cl")]
    [InlineData("O=[N+]([O-])c1ccccc1")]
    public void NeverDrawALineThroughLetters(string code)
    {
        var drawing = Draw(code);

        foreach (var letters in drawing.Letters)
        {
            foreach (var line in drawing.Lines)
            {
                for (var part = 0.0; part <= 1; part += 0.05)
                {
                    var (x, y) = (line.X1 + (line.X2 - line.X1) * part, line.Y1 + (line.Y2 - line.Y1) * part);
                    Assert.False(
                        Math.Abs(x - letters.X) < letters.Width * 0.4 && Math.Abs(y - letters.Y) < letters.Size * 0.3,
                        $"A line goes through {letters.Text}.");
                }
            }
        }
    }

    [Fact]
    public void PutTheSecondLineInsideTheRing()
    {
        var toluene = MoleculeReader.Read("Cc1ccccc1").Molecule!;
        var ring = toluene.Atoms.Skip(1).ToList();
        var (x, y) = (ring.Average(atom => atom.X), ring.Average(atom => atom.Y));

        // The six sides are 0.87 from the middle, and the lines inside nearer.
        var distances = new MoleculeDrawing(toluene).Lines
            .Select(line => Math.Sqrt(Math.Pow((line.X1 + line.X2) / 2 - x, 2) + Math.Pow((line.Y1 + line.Y2) / 2 - y, 2))).ToList();
        Assert.Equal(3, distances.Count(distance => distance < 0.8));
        Assert.Equal(6, distances.Count(distance => distance is > 0.8 and < 0.9));
    }

    [Fact]
    public void DrawAWedgeOrDashesOutOfThePage()
    {
        MoleculeDrawing With(BondSide side) => new(new([new("C", 0, 0, 1), new("C", 1, 0, 3)], [new(0, 1, 1, side)]));

        var wedge = Assert.Single(With(BondSide.Front).Wedges);
        Assert.Equal((0, 0), (wedge.X1, wedge.Y1));
        Assert.True(With(BondSide.Back).Lines.Count > 3);
        Assert.Empty(With(BondSide.Back).Wedges);
    }

    // Three lines that lie flat are higher than their atoms.
    [Fact]
    public void KnowHowLargeItIs()
    {
        var acetylene = new MoleculeDrawing(new([new("C", 0, 0, 1), new("C", 1, 0, 1)], [new(0, 1, 3)]));

        Assert.True(acetylene.Top < -0.16 && acetylene.Bottom > 0.16);
        Assert.True(acetylene.Left < 0 && acetylene.Right > 1);
    }

    [Fact]
    public void DrawNothingForNothing()
    {
        var empty = new MoleculeDrawing(Molecule.Empty);

        Assert.Empty(empty.Lines);
        Assert.Empty(empty.Letters);
    }
}
