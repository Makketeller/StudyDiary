// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class MoleculeFormulaShould
{
    [Theory]
    [InlineData("Cc1ccccc1", "C7H8", "C₇H₈")]
    [InlineData("O", "H2O", "H₂O")]
    [InlineData("N", "NH3", "NH₃")]
    [InlineData("OS(=O)(=O)O", "H2SO4", "H₂SO₄")]
    [InlineData("OP(=O)(O)O", "H3PO4", "H₃PO₄")]
    [InlineData("O=C=O", "CO2", "CO₂")]
    [InlineData("C(Cl)(Cl)Cl", "CHCl3", "CHCl₃")]
    [InlineData("Cl", "HCl", "HCl")]
    [InlineData("CCCCCCCCCCCC", "C12H26", "C₁₂H₂₆")]
    [InlineData("C[N+](C)(C)CCO", "C5H14NO+", "C₅H₁₄NO⁺")]
    [InlineData("[O-]S(=O)(=O)[O-]", "SO42−", "SO₄²⁻")]
    public void CountTheAtoms(string code, string formula, string shown)
    {
        var molecule = MoleculeReader.Read(code).Molecule!;

        Assert.Equal(formula, MoleculeFormula.Of(molecule));
        Assert.Equal(shown, MoleculeFormula.ToShow(molecule));
    }

    [Fact]
    public void BeEmptyForNothing() => Assert.Equal("", MoleculeFormula.Of(Molecule.Empty));
}
