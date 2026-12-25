// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class ConstantShould
{
    [Fact]
    public void BeOneOfMany()
    {
        Assert.True(Constant.All.Count >= 50);
        Assert.Equal(Constant.All.Select(constant => constant.Name).Distinct(), Constant.All.Select(constant => constant.Name));
        Assert.All(Constant.All, constant => Assert.All(
            new[] { constant.Group, constant.Name, constant.Symbol, constant.Digits }, words => Assert.False(string.IsNullOrWhiteSpace(words))));
    }

    [Theory]
    [InlineData("Speed of light", @"c = 2.998\times 10^{8}\,\mathrm{m\,s^{-1}}")]
    [InlineData("Planck constant", @"h = 6.626\times 10^{-34}\,\mathrm{J\,s}")]
    [InlineData("Elementary charge", @"e = 1.602\times 10^{-19}\,\mathrm{C}")]
    [InlineData("Gas constant", @"R = 8.314\,\mathrm{J\,mol^{-1}\,K^{-1}}")]
    [InlineData("Standard gravity", @"g = 9.807\,\mathrm{m\,s^{-2}}")]
    [InlineData("Avogadro constant", @"N_\mathrm{A} = 6.022\times 10^{23}\,\mathrm{mol^{-1}}")]
    [InlineData("Electron mass in MeV", @"m_\mathrm{e}c^2 = 0.5110\,\mathrm{MeV}")]
    [InlineData("Proton mass in MeV", @"m_\mathrm{p}c^2 = 938.3\,\mathrm{MeV}")]
    [InlineData("Proton-electron mass ratio", @"m_\mathrm{p}/m_\mathrm{e} = 1836")]
    [InlineData("Inverse fine-structure constant", @"\alpha^{-1} = 137.0")]
    [InlineData("von Klitzing constant", @"R_\mathrm{K} = 25\,813\,\mathrm{\Omega}")]
    [InlineData("Electron g-factor", @"g_\mathrm{e} = -2.002")]
    [InlineData("Josephson constant", @"K_\mathrm{J} = 4.836\times 10^{14}\,\mathrm{Hz\,V^{-1}}")]
    [InlineData("Fine-structure constant", @"\alpha = 7.297\times 10^{-3}")]
    public void HaveFourDigits(string name, string latex) => Assert.Equal(latex, Named(name).Rounded);

    [Theory]
    [InlineData("Speed of light", @"c = 299\,792\,458\,\mathrm{m\,s^{-1}}")]
    [InlineData("Gravitational constant", @"G = 6.674\,30(15)\times 10^{-11}\,\mathrm{m^{3}\,kg^{-1}\,s^{-2}}")]
    [InlineData("Reduced Planck constant", @"\hbar = 1.054\,571\,817\ldots\times 10^{-34}\,\mathrm{J\,s}")]
    public void HaveAllThatAreKnown(string name, string latex) => Assert.Equal(latex, Named(name).Full);

    // The fewest digits that differ: a slip in the file would show here.
    [Fact]
    public void KeepTheRelationsBetweenThem()
    {
        double Value(string name)
        {
            var constant = Named(name);
            var digits = new string([.. constant.Digits.TakeWhile(sign => sign is not ('(' or '…')).Where(sign => sign != ' ')]);
            return double.Parse(digits, System.Globalization.CultureInfo.InvariantCulture) * Math.Pow(10, constant.Power);
        }

        void Same(double expected, string name) => Assert.Equal(1, Value(name) / expected, 1e-6);

        var (c, h, e, k, n) = (Value("Speed of light"), Value("Planck constant"), Value("Elementary charge"), Value("Boltzmann constant"), Value("Avogadro constant"));
        var (hbar, me, eps) = (h / 2 / Math.PI, Value("Electron mass"), Value("Vacuum permittivity"));
        Same(hbar, "Reduced Planck constant");
        Same(k * n, "Gas constant");
        Same(e * n, "Faraday constant");
        Same(h / e, "Planck constant in eV");
        Same(hbar / e, "Reduced Planck constant in eV");
        Same(k / e, "Boltzmann constant in eV");
        Same(me * c * c / e / 1e6, "Electron mass in MeV");
        Same(Value("Proton mass") * c * c / e / 1e6, "Proton mass in MeV");
        Same(Value("Neutron mass") * c * c / e / 1e6, "Neutron mass in MeV");
        Same(Value("Atomic mass constant") * c * c / e / 1e6, "Atomic mass constant in MeV");
        Same(Value("Proton mass") / me, "Proton-electron mass ratio");
        var alpha = e * e / (4 * Math.PI * eps * hbar * c);
        Same(alpha, "Fine-structure constant");
        Same(1 / alpha, "Inverse fine-structure constant");
        Same(hbar / me / c / alpha, "Bohr radius");
        Same(alpha * alpha * me * c / 2 / h, "Rydberg constant");
        Same(alpha * alpha * me * c * c, "Hartree energy");
        Same(alpha * alpha * me * c * c / e, "Hartree energy in eV");
        Same(alpha * alpha * me * c * c / e / 2, "Rydberg energy in eV");
        Same(h / me / c, "Compton wavelength");
        Same(alpha * hbar / me / c, "Classical electron radius");
        Same(8 * Math.PI / 3 * Math.Pow(alpha * hbar / me / c, 2), "Thomson cross section");
        Same(1 / eps / c / c, "Vacuum permeability");
        Same(1 / eps / c, "Vacuum impedance");
        Same(e * hbar / 2 / me, "Bohr magneton");
        Same(hbar / 2 / me, "Bohr magneton in eV");
        Same(e * hbar / 2 / Value("Proton mass"), "Nuclear magneton");
        Same(-Value("Electron g-factor") * e / 2 / me, "Electron gyromagnetic ratio");
        Same(h / 2 / e, "Magnetic flux quantum");
        Same(2 * e * e / h, "Conductance quantum");
        Same(h / e / e, "von Klitzing constant");
        Same(2 * e / h, "Josephson constant");
        Same(2 * Math.Pow(Math.PI, 5) * Math.Pow(k, 4) / (15 * Math.Pow(h, 3) * c * c), "Stefan-Boltzmann constant");
        Same(h * c / k / 4.965114231744276, "Wien displacement constant");
        Same(k * n * 273.15 / 1e5, "Molar volume of an ideal gas");
        Same(k * n * 273.15 / 101325, "Molar volume of an ideal gas at 1 atm");
        var g = Value("Gravitational constant");
        Same(Math.Sqrt(hbar * g / Math.Pow(c, 3)), "Planck length");
        Same(Math.Sqrt(hbar * g / Math.Pow(c, 5)), "Planck time");
        Same(Math.Sqrt(hbar * c / g), "Planck mass");
        Same(Math.Sqrt(hbar * c / g) * c * c / k, "Planck temperature");
    }

    [Fact]
    public void BeDrawn() => Assert.All(
        Constant.All.SelectMany(constant => new[] { constant.Rounded, constant.Full, constant.RoundedValue, constant.FullValue }),
        latex => Assert.Null(FormulaReader.Read(latex, isOnItsOwn: false).Problem));

    [Fact]
    public void BeKnownAgainInAText() => Assert.All(Constant.All, constant =>
    {
        foreach (var latex in new[] { constant.Rounded, constant.Full })
        {
            var tag = Assert.Single(MarkdownReader.TagsIn($"With ${latex}$ it is $x$."));
            Assert.Equal((ImageKind.Constant, 5, 5 + latex.Length + 2), (tag.Kind, tag.Open, tag.End));
        }
    });

    [Theory]
    [InlineData("$h = 6.626$")]
    [InlineData(@"$$c = 2.998\times 10^{8}\,\mathrm{m\,s^{-1}}")]
    [InlineData(@"`$c = 2.998\times 10^{8}\,\mathrm{m\,s^{-1}}$`")]
    [InlineData("It costs $5 or $6")]
    public void BeATagOnlyWhenItIsWhole(string text) => Assert.Empty(MarkdownReader.TagsIn(text));

    [Fact]
    public void StandAmongTheImagesInTheirOrder()
    {
        var text = $"![A](smiles:CCO) ${Named("Speed of light").Rounded}$ ![B](<graph:y=x>)";

        Assert.Equal(
            [ImageKind.Molecule, ImageKind.Constant, ImageKind.Graph],
            MarkdownReader.TagsIn(text).Select(tag => tag.Kind));
    }

    internal static Constant Named(string name) => Constant.All.Single(constant => constant.Name == name);
}
