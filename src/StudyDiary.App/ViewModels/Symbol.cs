// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One thing the symbol panel can write (DESIGN §9). Symbols are data, so
/// adding one is adding a line to <see cref="SymbolGroup.All"/>.
/// </summary>
/// <param name="Name">What it is called by someone who does not know LaTeX.</param>
/// <param name="Latex">What it writes, with a <see cref="Blank"/> for each part left to fill in.</param>
/// <param name="Example">What its button shows, when the blanks alone would say little.</param>
/// <param name="AlsoKnownAs">Other words it is found by.</param>
public sealed record Symbol(string Name, string Latex, string? Example = null, string AlsoKnownAs = "")
{
    public const char Blank = '□';

    public string Drawn => Example ?? Latex;

    /// <summary>True for what only means something inside "\ce{…}".</summary>
    public bool IsChemistry { get; init; }

    /// <summary>True for what has several rows, and so gets lines of its own where there is room.</summary>
    public bool HasRows { get; init; }

    /// <summary>What the pointer says: the name, and the LaTeX for whoever wants to learn it.</summary>
    public string Tip => $"{Name}   {Latex.Replace(Blank, '…')}";
}

/// <summary>Symbols under one heading.</summary>
/// <param name="ShowsNames">
/// False for single signs, which are known by their looks: they stand closer
/// together, with the name only under the pointer.
/// </param>
public sealed record SymbolGroup(string Name, bool ShowsNames, IReadOnlyList<Symbol> Symbols)
{
    /// <summary>Every symbol, in the order of the panel.</summary>
    public static IReadOnlyList<SymbolGroup> All { get; } =
    [
        new("Building blocks", ShowsNames: true,
        [
            new("fraction", @"\frac{□}{□}", @"\frac{a}{b}", "divide division over ratio quotient"),
            new("power", @"□^{□}", "x^n", "exponent superscript raised squared"),
            new("index", @"□_{□}", "x_n", "subscript"),
            new("index and power", @"□_{□}^{□}", "x_i^n", "subscript superscript exponent"),
            new("root", @"\sqrt{□}", @"\sqrt{x}", "square"),
            new("nth root", @"\sqrt[□]{□}", @"\sqrt[n]{x}", "cube"),
            new("sum", @"\sum_{□}^{□}", @"\sum_{i=0}^{n}", "sigma series add"),
            new("product", @"\prod_{□}^{□}", @"\prod_{i=1}^{n}", "multiply"),
            new("integral", @"\int_{□}^{□}", @"\int_a^b", "integrate"),
            new("closed integral", @"\oint_{□}", @"\oint_C", "loop contour line"),
            new("double integral", @"\iint_{□}", @"\iint_S", "surface"),
            new("triple integral", @"\iiint_{□}", @"\iiint_V", "volume"),
            new("limit", @"\lim_{□ \to □}", @"\lim_{x \to 0}", "approaches"),
            new("derivative", @"\frac{d□}{d□}", @"\frac{df}{dx}", "differentiate"),
            new("partial derivative", @"\frac{\partial □}{\partial □}", @"\frac{\partial f}{\partial x}", "differentiate"),
        ]),
        new("Letters with marks", ShowsNames: true,
        [
            new("vector", @"\vec{□}", @"\vec{v}", "arrow"),
            new("bold", @"\mathbf{□}", @"\mathbf{v}", "vector matrix"),
            new("hat", @"\hat{□}", @"\hat{H}", "operator unit"),
            new("bar", @"\bar{□}", @"\bar{x}", "mean average overline conjugate"),
            new("tilde", @"\tilde{□}", @"\tilde{x}", "wave"),
            new("dot", @"\dot{□}", @"\dot{x}", "time derivative velocity"),
            new("two dots", @"\ddot{□}", @"\ddot{x}", "second time derivative acceleration double"),
            new("words", @"\text{□}", @"\text{if}", "text upright"),
        ]),
        new("Brackets", ShowsNames: true,
        [
            new("round brackets", @"\left( □ \right)", @"\left( x \right)", "parentheses parenthesis"),
            new("square brackets", @"\left[ □ \right]", @"\left[ x \right]", "commutator"),
            new("curly brackets", @"\left\{ □ \right\}", @"\left\{ x \right\}", "braces set"),
            new("absolute value", @"\left| □ \right|", @"\left| x \right|", "modulus magnitude"),
            new("norm", @"\left\| □ \right\|", @"\left\| x \right\|", "length magnitude"),
            new("average", @"\langle □ \rangle", @"\langle x \rangle", "mean expectation angle"),
            new("bra", @"\langle □ |", @"\langle \phi |", "dirac quantum state"),
            new("ket", @"| □ \rangle", @"| \psi \rangle", "dirac quantum state"),
            new("bra and ket", @"\langle □ | □ \rangle", @"\langle \phi | \psi \rangle", "braket dirac overlap inner product"),
        ]),
        new("In rows", ShowsNames: true,
        [
            new("matrix", @"\begin{pmatrix} □ & □ \\ □ & □ \end{pmatrix}", @"\begin{pmatrix} a & b \\ c & d \end{pmatrix}") { HasRows = true },
            new("column", @"\begin{pmatrix} □ \\ □ \end{pmatrix}", @"\begin{pmatrix} x \\ y \end{pmatrix}", "vector") { HasRows = true },
            new("determinant", @"\begin{vmatrix} □ & □ \\ □ & □ \end{vmatrix}", @"\begin{vmatrix} a & b \\ c & d \end{vmatrix}") { HasRows = true },
            new("cases", @"\begin{cases} □ & □ \\ □ & □ \end{cases}", @"\begin{cases} 1 & x > 0 \\ 0 & x < 0 \end{cases}", "piecewise if otherwise") { HasRows = true },
            new("steps", @"\begin{aligned} □ &= □ \\ &= □ \end{aligned}", @"\begin{aligned} a &= b \\ &= c \end{aligned}", "aligned derivation equations lines") { HasRows = true },
        ]),
        new("Chemistry", ShowsNames: true,
        [
            new("formula", "□", @"\ce{H2O}", "chemical molecule compound chemistry") { IsChemistry = true },
            new("charge", "□^{□}", @"\ce{SO4^{2-}}", "ion") { IsChemistry = true },
            new("reaction", "□ -> □", @"\ce{A -> B}", "chemical arrow yields") { IsChemistry = true },
            new("equilibrium", "□ <=> □", @"\ce{A <=> B}", "chemical reaction reversible arrow") { IsChemistry = true },
            new("with conditions", "□ ->[□] □", @"\ce{A ->[\Delta] B}", "chemical reaction arrow above heat catalyst") { IsChemistry = true },
            new("resonance", "□ <-> □", @"\ce{A <-> B}", "arrow mesomeric") { IsChemistry = true },
            new("isotope", "^{□}_{□}{□}", @"\ce{^{14}_{6}C}", "nucleus mass number nuclear") { IsChemistry = true },
            new("gas given off", "□ ^", @"\ce{H2 ^}", "evolves up arrow") { IsChemistry = true },
            new("precipitate", "□ v", @"\ce{AgCl v}", "falls down arrow solid") { IsChemistry = true },
            new("dissolved", "□(aq)", @"\ce{Na+(aq)}", "aqueous water state solution") { IsChemistry = true },
            new("double bond", "□=□", @"\ce{C=O}") { IsChemistry = true },
            new("triple bond", "□#□", @"\ce{N#N}") { IsChemistry = true },
            new("value with unit", @"\pu{□}", @"\pu{5 kJ/mol}", "physical units quantity number"),
        ]),
        new("Greek letters", ShowsNames: false,
        [
            new("alpha", @"\alpha"), new("beta", @"\beta"), new("gamma", @"\gamma"), new("delta", @"\delta"),
            new("epsilon", @"\varepsilon"), new("zeta", @"\zeta"), new("eta", @"\eta"), new("theta", @"\theta"),
            new("iota", @"\iota"), new("kappa", @"\kappa"), new("lambda", @"\lambda"), new("mu", @"\mu", AlsoKnownAs: "micro"),
            new("nu", @"\nu"), new("xi", @"\xi"), new("pi", @"\pi"), new("rho", @"\rho"),
            new("sigma", @"\sigma"), new("tau", @"\tau"), new("upsilon", @"\upsilon"), new("phi", @"\phi"),
            new("curly phi", @"\varphi"), new("chi", @"\chi"), new("psi", @"\psi"), new("omega", @"\omega"),
            new("capital gamma", @"\Gamma"), new("capital delta", @"\Delta", AlsoKnownAs: "change difference"),
            new("capital theta", @"\Theta"), new("capital lambda", @"\Lambda"),
            new("capital xi", @"\Xi"), new("capital pi", @"\Pi"), new("capital sigma", @"\Sigma"), new("capital phi", @"\Phi"),
            new("capital psi", @"\Psi"), new("capital omega", @"\Omega", AlsoKnownAs: "ohm"),
        ]),
        new("Signs", ShowsNames: false,
        [
            new("dot product", @"\cdot", AlsoKnownAs: "times multiply"),
            new("times", @"\times", AlsoKnownAs: "multiply cross product"),
            new("plus or minus", @"\pm"),
            new("minus or plus", @"\mp"),
            new("not equal", @"\neq"),
            new("approximately", @"\approx", AlsoKnownAs: "about almost equal"),
            new("identical", @"\equiv", AlsoKnownAs: "equivalent defined"),
            new("proportional to", @"\propto"),
            new("of the order of", @"\sim", AlsoKnownAs: "similar tilde about"),
            new("less than or equal", @"\leq", AlsoKnownAs: "smaller at most"),
            new("greater than or equal", @"\geq", AlsoKnownAs: "larger at least"),
            new("much less than", @"\ll", AlsoKnownAs: "smaller"),
            new("much greater than", @"\gg", AlsoKnownAs: "larger"),
            new("infinity", @"\infty"),
            new("partial", @"\partial", AlsoKnownAs: "derivative"),
            new("nabla", @"\nabla", AlsoKnownAs: "gradient divergence curl del"),
            new("h-bar", @"\hbar", AlsoKnownAs: "planck hbar reduced"),
            new("script l", @"\ell", AlsoKnownAs: "ell length"),
            new("degrees", @"^\circ", @"90^\circ", "angle temperature"),
            new("dagger", @"^\dagger", @"A^\dagger", "adjoint conjugate transpose"),
            new("arrow", @"\to", AlsoKnownAs: "right approaches goes"),
            new("implies", @"\Rightarrow", AlsoKnownAs: "arrow follows"),
            new("if and only if", @"\Leftrightarrow", AlsoKnownAs: "arrow equivalent"),
            new("maps to", @"\mapsto", AlsoKnownAs: "arrow function"),
            new("element of", @"\in", AlsoKnownAs: "in belongs set"),
            new("not element of", @"\notin", AlsoKnownAs: "in belongs set"),
            new("subset", @"\subset"),
            new("union", @"\cup", AlsoKnownAs: "set"),
            new("intersection", @"\cap", AlsoKnownAs: "set"),
            new("empty set", @"\emptyset"),
            new("for all", @"\forall", AlsoKnownAs: "every"),
            new("there exists", @"\exists"),
            new("real numbers", @"\mathbb{R}", AlsoKnownAs: "set"),
            new("complex numbers", @"\mathbb{C}", AlsoKnownAs: "set"),
            new("whole numbers", @"\mathbb{Z}", AlsoKnownAs: "integers set"),
            new("natural numbers", @"\mathbb{N}", AlsoKnownAs: "set"),
            new("tensor product", @"\otimes", AlsoKnownAs: "circle times"),
            new("direct sum", @"\oplus", AlsoKnownAs: "circle plus"),
            new("perpendicular", @"\perp", AlsoKnownAs: "orthogonal"),
            new("parallel", @"\parallel"),
            new("and so on", @"\dots", AlsoKnownAs: "dots ellipsis"),
            new("sine", @"\sin", AlsoKnownAs: "function"),
            new("cosine", @"\cos", AlsoKnownAs: "function"),
            new("tangent", @"\tan", AlsoKnownAs: "function"),
            new("exponential", @"\exp", AlsoKnownAs: "function"),
            new("natural logarithm", @"\ln", AlsoKnownAs: "function"),
            new("logarithm", @"\log", AlsoKnownAs: "function"),
        ]),
    ];
}
