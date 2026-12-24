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
public sealed partial record SymbolGroup(string Name, bool ShowsNames, IReadOnlyList<Symbol> Symbols)
{
    /// <summary>Every symbol, in the order of the panel.</summary>
    public static IReadOnlyList<SymbolGroup> All => [.. Everyday, .. Wider];

    /// <summary>What is asked for most, and what the panel opens with.</summary>
    public static IReadOnlyList<SymbolGroup> Everyday { get; } =
    [
        new("Building blocks", ShowsNames: true,
        [
            new("fraction", @"\frac{□}{□}", @"\frac{a}{b}", "divide division over ratio quotient divided part"),
            new("power", @"□^{□}", "x^n", "exponent superscript raised squared to the square x squared"),
            new("index", @"□_{□}", "x_n", "subscript lower number below"),
            new("index and power", @"□_{□}^{□}", "x_i^n", "subscript superscript exponent"),
            new("root", @"\sqrt{□}", @"\sqrt{x}", "square radical"),
            new("nth root", @"\sqrt[□]{□}", @"\sqrt[n]{x}", "cube cubic radical"),
            new("sum", @"\sum_{□}^{□}", @"\sum_{i=0}^{n}", "sigma series add summation total"),
            new("product", @"\prod_{□}^{□}", @"\prod_{i=1}^{n}", "multiply pi"),
            new("integral", @"\int_{□}^{□}", @"\int_a^b", "integrate area antiderivative"),
            new("closed integral", @"\oint_{□}", @"\oint_C", "loop contour line circle path"),
            new("double integral", @"\iint_{□}", @"\iint_S", "surface"),
            new("triple integral", @"\iiint_{□}", @"\iiint_V", "volume"),
            new("limit", @"\lim_{□ \to □}", @"\lim_{x \to 0}", "approaches tends lim"),
            new("derivative", @"\frac{d□}{d□}", @"\frac{df}{dx}", "differentiate differential rate change slope dx"),
            new("second derivative", @"\frac{d^2 □}{d □^2}", @"\frac{d^2 f}{dx^2}", "twice differentiate curvature acceleration"),
            new("partial derivative", @"\frac{\partial □}{\partial □}", @"\frac{\partial f}{\partial x}", "differentiate differential del"),
            new("value at limits", @"\left. □ \right|_{□}^{□}", @"\left. F \right|_a^b", "evaluated at between bar integral"),
            new("binomial", @"\binom{□}{□}", @"\binom{n}{k}", "choose combinations coefficient over"),
            new("inverse", @"□^{-1}", "A^{-1}", "reciprocal minus one matrix function"),
            new("transpose", @"□^{\mathsf{T}}", @"A^{\mathsf{T}}", "transposed matrix flipped"),
            new("written above", @"\overset{□}{□}", @"\overset{!}{=}", "over on top stacked equals sign"),
            new("brace below", @"\underbrace{□}_{□}", @"\underbrace{a+b}_{c}", "underbrace curly under comment explain"),
            new("brace above", @"\overbrace{□}^{□}", @"\overbrace{a+b}^{c}", "overbrace curly over comment explain"),
            new("box", @"\boxed{□}", @"\boxed{x}", "boxed frame result answer"),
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
            new("line above", @"\overline{□}", @"\overline{AB}", "overline long bar conjugate segment"),
            new("line below", @"\underline{□}", @"\underline{x}", "underlined underscore"),
            new("script letter", @"\mathcal{□}", @"\mathcal{L}", "calligraphic curly fancy lagrangian hamiltonian laplace fourier transform"),
            new("double-struck letter", @"\mathbb{□}", @"\mathbb{E}", "blackboard bold set numbers expectation"),
            new("words", @"\text{□}", @"\text{if}", "text upright"),
        ]),
        new("Brackets", ShowsNames: true,
        [
            new("round brackets", @"\left( □ \right)", @"\left( x \right)", "parentheses parenthesis curved big"),
            new("square brackets", @"\left[ □ \right]", @"\left[ x \right]", "commutator"),
            new("curly brackets", @"\left\{ □ \right\}", @"\left\{ x \right\}", "braces set"),
            new("absolute value", @"\left| □ \right|", @"\left| x \right|", "modulus magnitude"),
            new("norm", @"\left\| □ \right\|", @"\left\| x \right\|", "length magnitude"),
            new("round down", @"\lfloor □ \rfloor", @"\lfloor x \rfloor", "floor integer part brackets"),
            new("round up", @"\lceil □ \rceil", @"\lceil x \rceil", "ceiling integer brackets"),
            new("average", @"\langle □ \rangle", @"\langle x \rangle", "mean expectation angle brackets"),
            new("bra", @"\langle □ |", @"\langle \phi |", "dirac quantum state"),
            new("ket", @"| □ \rangle", @"| \psi \rangle", "dirac quantum state"),
            new("bra and ket", @"\langle □ | □ \rangle", @"\langle \phi | \psi \rangle", "braket dirac overlap inner product"),
        ]),
        new("In rows", ShowsNames: true,
        [
            new("matrix", @"\begin{pmatrix} □ & □ \\ □ & □ \end{pmatrix}", @"\begin{pmatrix} a & b \\ c & d \end{pmatrix}", "table grid array rows columns") { HasRows = true },
            new("larger matrix", @"\begin{pmatrix} □ & □ & □ \\ □ & □ & □ \\ □ & □ & □ \end{pmatrix}", @"\begin{pmatrix} a & b & c \\ d & e & f \\ g & h & i \end{pmatrix}", "3x3 three by") { HasRows = true },
            new("bracket matrix", @"\begin{bmatrix} □ & □ \\ □ & □ \end{bmatrix}", @"\begin{bmatrix} a & b \\ c & d \end{bmatrix}", "bmatrix square brackets") { HasRows = true },
            new("column", @"\begin{pmatrix} □ \\ □ \end{pmatrix}", @"\begin{pmatrix} x \\ y \end{pmatrix}", "vector") { HasRows = true },
            new("determinant", @"\begin{vmatrix} □ & □ \\ □ & □ \end{vmatrix}", @"\begin{vmatrix} a & b \\ c & d \end{vmatrix}", "matrix") { HasRows = true },
            new("cases", @"\begin{cases} □ & □ \\ □ & □ \end{cases}", @"\begin{cases} 1 & x > 0 \\ 0 & x < 0 \end{cases}", "piecewise if otherwise brace function conditions") { HasRows = true },
            new("equation system", @"\begin{cases} □ = □ \\ □ = □ \end{cases}", @"\begin{cases} x + y = 3 \\ x - y = 1 \end{cases}", "equations simultaneous linear set several two unknowns brace") { HasRows = true },
            new("three equations", @"\begin{cases} □ = □ \\ □ = □ \\ □ = □ \end{cases}", @"\begin{cases} x = 1 \\ y = 2 \\ z = 3 \end{cases}", "equation system simultaneous linear set several unknowns brace") { HasRows = true },
            new("steps", @"\begin{aligned} □ &= □ \\ &= □ \end{aligned}", @"\begin{aligned} a &= b \\ &= c \end{aligned}", "aligned derivation equations lines align calculation equals") { HasRows = true },
        ]),
        new("Chemistry", ShowsNames: true,
        [
            new("formula", "□", @"\ce{H2O}", "chemical molecule compound chemistry") { IsChemistry = true },
            new("charge", "□^{□}", @"\ce{SO4^{2-}}", "ion chemistry") { IsChemistry = true },
            new("reaction", "□ -> □", @"\ce{A -> B}", "chemical arrow yields chemistry") { IsChemistry = true },
            new("equilibrium", "□ <=> □", @"\ce{A <=> B}", "chemical reaction reversible arrow chemistry") { IsChemistry = true },
            new("with conditions", "□ ->[□] □", @"\ce{A ->[\Delta] B}", "chemical reaction arrow above heat catalyst chemistry") { IsChemistry = true },
            new("resonance", "□ <-> □", @"\ce{A <-> B}", "arrow mesomeric chemistry") { IsChemistry = true },
            new("isotope", "^{□}_{□}{□}", @"\ce{^{14}_{6}C}", "nucleus mass number nuclear chemistry") { IsChemistry = true },
            new("gas given off", "□ ^", @"\ce{H2 ^}", "evolves up arrow chemistry") { IsChemistry = true },
            new("precipitate", "□ v", @"\ce{AgCl v}", "falls down arrow solid chemistry") { IsChemistry = true },
            new("dissolved", "□(aq)", @"\ce{Na+(aq)}", "aqueous water state solution chemistry") { IsChemistry = true },
            new("double bond", "□=□", @"\ce{C=O}", "chemistry") { IsChemistry = true },
            new("triple bond", "□#□", @"\ce{N#N}", "chemistry") { IsChemistry = true },
            new("value with unit", @"\pu{□}", @"\pu{5 kJ/mol}", "physical units quantity number measurement chemistry"),
        ]),
        new("Greek letters", ShowsNames: false,
        [
            new("alpha", @"\alpha"), new("beta", @"\beta"), new("gamma", @"\gamma"), new("delta", @"\delta"),
            new("epsilon", @"\varepsilon"), new("zeta", @"\zeta"), new("eta", @"\eta"), new("theta", @"\theta"),
            new("iota", @"\iota"), new("kappa", @"\kappa"), new("lambda", @"\lambda"), new("mu", @"\mu", AlsoKnownAs: "micro"),
            new("nu", @"\nu"), new("xi", @"\xi"), new("pi", @"\pi"), new("rho", @"\rho"),
            new("sigma", @"\sigma"), new("tau", @"\tau"), new("upsilon", @"\upsilon"), new("phi", @"\phi"),
            new("curly phi", @"\varphi"), new("other epsilon", @"\epsilon"), new("curly theta", @"\vartheta"),
            new("curly rho", @"\varrho"), new("final sigma", @"\varsigma"), new("curly pi", @"\varpi"), new("chi", @"\chi"), new("psi", @"\psi"), new("omega", @"\omega"),
            new("capital gamma", @"\Gamma"), new("capital delta", @"\Delta", AlsoKnownAs: "change difference"),
            new("capital theta", @"\Theta"), new("capital lambda", @"\Lambda"),
            new("capital xi", @"\Xi"), new("capital pi", @"\Pi"), new("capital sigma", @"\Sigma"), new("capital phi", @"\Phi"),
            new("capital psi", @"\Psi"), new("capital omega", @"\Omega", AlsoKnownAs: "ohm"),
        ]),
        new("Signs", ShowsNames: false,
        [
            new("dot product", @"\cdot", AlsoKnownAs: "times multiply multiplication scalar sdot"),
            new("times", @"\times", AlsoKnownAs: "multiply cross product multiplication cross"),
            new("plus or minus", @"\pm", AlsoKnownAs: "plusminus uncertainty error"),
            new("minus or plus", @"\mp"),
            new("not equal", @"\neq", AlsoKnownAs: "unequal different ne"),
            new("approximately", @"\approx", AlsoKnownAs: "about almost equal roughly"),
            new("identical", @"\equiv", AlsoKnownAs: "equivalent defined"),
            new("proportional to", @"\propto"),
            new("of the order of", @"\sim", AlsoKnownAs: "similar tilde about"),
            new("less than or equal", @"\leq", AlsoKnownAs: "smaller at most le"),
            new("greater than or equal", @"\geq", AlsoKnownAs: "larger at least ge"),
            new("much less than", @"\ll", AlsoKnownAs: "smaller"),
            new("much greater than", @"\gg", AlsoKnownAs: "larger"),
            new("infinity", @"\infty", AlsoKnownAs: "infinite endless"),
            new("partial", @"\partial", AlsoKnownAs: "derivative"),
            new("nabla", @"\nabla", AlsoKnownAs: "gradient divergence curl del grad triangle"),
            new("h-bar", @"\hbar", AlsoKnownAs: "planck hbar reduced"),
            new("script l", @"\ell", AlsoKnownAs: "ell length"),
            new("degrees", @"^\circ", @"90^\circ", "angle temperature degree"),
            new("dagger", @"^\dagger", @"A^\dagger", "adjoint conjugate transpose dag"),
            new("tensor product", @"\otimes", AlsoKnownAs: "circle times"),
            new("direct sum", @"\oplus", AlsoKnownAs: "circle plus"),
            new("perpendicular", @"\perp", AlsoKnownAs: "orthogonal normal right angle bot"),
            new("parallel", @"\parallel"),
            new("and so on", @"\dots", AlsoKnownAs: "dots ellipsis ldots"),
            new("division sign", @"\div", AlsoKnownAs: "divided divide"),
            new("star", @"\ast", AlsoKnownAs: "asterisk convolution conjugate"),
            new("small circle", @"\circ", AlsoKnownAs: "composition composed after ring"),
            new("circle with dot", @"\odot", AlsoKnownAs: "sun solar out of page"),
            new("equal by definition", @"\triangleq", AlsoKnownAs: "defined triangle"),
            new("congruent", @"\cong", AlsoKnownAs: "isomorphic equal shape"),
            new("asymptotically equal", @"\simeq", AlsoKnownAs: "approximately similar"),
            new("less than or about", @"\lesssim", AlsoKnownAs: "smaller approximately"),
            new("greater than or about", @"\gtrsim", AlsoKnownAs: "larger approximately"),
            new("angle", @"\angle"),
            new("prime", @"\prime", AlsoKnownAs: "derivative dash minutes"),
            new("real part", @"\Re", AlsoKnownAs: "complex"),
            new("imaginary part", @"\Im", AlsoKnownAs: "complex"),
            new("aleph", @"\aleph", AlsoKnownAs: "cardinality infinite"),
            new("dots in the middle", @"\cdots", AlsoKnownAs: "ellipsis so on centred"),
            new("dots downwards", @"\vdots", AlsoKnownAs: "ellipsis vertical matrix"),
            new("diagonal dots", @"\ddots", AlsoKnownAs: "ellipsis matrix"),
        ]),
        new("Sets and logic", ShowsNames: false,
        [
            new("element of", @"\in", AlsoKnownAs: "in belongs set"),
            new("not element of", @"\notin", AlsoKnownAs: "in belongs set"),
            new("subset", @"\subset"),
            new("union", @"\cup", AlsoKnownAs: "set"),
            new("intersection", @"\cap", AlsoKnownAs: "set"),
            new("empty set", @"\emptyset"),
            new("for all", @"\forall", AlsoKnownAs: "every any each"),
            new("there exists", @"\exists", AlsoKnownAs: "some"),
            new("real numbers", @"\mathbb{R}", AlsoKnownAs: "set double-struck blackboard bold capital R"),
            new("complex numbers", @"\mathbb{C}", AlsoKnownAs: "set double-struck blackboard bold capital C"),
            new("whole numbers", @"\mathbb{Z}", AlsoKnownAs: "integers set double-struck blackboard bold capital Z"),
            new("natural numbers", @"\mathbb{N}", AlsoKnownAs: "set double-struck blackboard bold capital N"),
            new("rational numbers", @"\mathbb{Q}", AlsoKnownAs: "fractions set double-struck blackboard bold capital Q"),
            new("subset or equal", @"\subseteq", AlsoKnownAs: "contained inside set"),
            new("superset", @"\supset", AlsoKnownAs: "contains set"),
            new("superset or equal", @"\supseteq", AlsoKnownAs: "contains set"),
            new("set difference", @"\setminus", AlsoKnownAs: "without except minus backslash"),
            new("logical and", @"\land", AlsoKnownAs: "wedge both conjunction"),
            new("logical or", @"\lor", AlsoKnownAs: "vee either disjunction"),
            new("logical not", @"\neg", AlsoKnownAs: "negation lnot"),
            new("does not exist", @"\nexists", AlsoKnownAs: "there no none"),
            new("therefore", @"\therefore", AlsoKnownAs: "so hence three dots"),
            new("because", @"\because", AlsoKnownAs: "since three dots"),
        ]),
        new("Arrows", ShowsNames: false,
        [
            new("arrow", @"\to", AlsoKnownAs: "right approaches goes tends limit rightarrow"),
            new("implies", @"\Rightarrow", AlsoKnownAs: "arrow follows"),
            new("if and only if", @"\Leftrightarrow", AlsoKnownAs: "arrow equivalent iff"),
            new("maps to", @"\mapsto", AlsoKnownAs: "arrow function"),
            new("left arrow", @"\leftarrow", AlsoKnownAs: "back gets"),
            new("arrow both ways", @"\leftrightarrow", AlsoKnownAs: "left right double"),
            new("up arrow", @"\uparrow", AlsoKnownAs: "increases spin"),
            new("down arrow", @"\downarrow", AlsoKnownAs: "decreases spin"),
            new("implied by", @"\Leftarrow", AlsoKnownAs: "left arrow double impliedby"),
            new("long arrow", @"\longrightarrow", AlsoKnownAs: "right"),
            new("hooked arrow", @"\hookrightarrow", AlsoKnownAs: "right inclusion embedding"),
            new("back and forth", @"\rightleftharpoons", AlsoKnownAs: "arrow equilibrium reversible harpoons"),
            new("arrow up right", @"\nearrow", AlsoKnownAs: "diagonal increases"),
            new("arrow down right", @"\searrow", AlsoKnownAs: "diagonal decreases"),
        ]),
        new("Functions", ShowsNames: false,
        [
            new("sine", @"\sin", AlsoKnownAs: "function"),
            new("cosine", @"\cos", AlsoKnownAs: "function"),
            new("tangent", @"\tan", AlsoKnownAs: "function"),
            new("exponential", @"\exp", AlsoKnownAs: "function"),
            new("natural logarithm", @"\ln", AlsoKnownAs: "function"),
            new("logarithm", @"\log", AlsoKnownAs: "function"),
            new("arcsine", @"\arcsin", AlsoKnownAs: "function inverse sine"),
            new("arccosine", @"\arccos", AlsoKnownAs: "function inverse cosine"),
            new("arctangent", @"\arctan", AlsoKnownAs: "function inverse tangent"),
            new("hyperbolic sine", @"\sinh", AlsoKnownAs: "function"),
            new("hyperbolic cosine", @"\cosh", AlsoKnownAs: "function"),
            new("hyperbolic tangent", @"\tanh", AlsoKnownAs: "function"),
            new("maximum", @"\max", AlsoKnownAs: "largest greatest"),
            new("minimum", @"\min", AlsoKnownAs: "smallest least"),
            new("trace", @"\operatorname{tr}", AlsoKnownAs: "matrix diagonal"),
        ]),
    ];
}
