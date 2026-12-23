// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Papers;

namespace StudyDiary.Domain.Tests.Papers;

public class BibTeXReferenceShould
{
    private static BibTeXReference Read(string text) =>
        BibTeXReference.Read(text) ?? throw new InvalidOperationException("Nothing was read.");

    private static string TitleIn(string value) => Read($"@article{{k, title = {value}}}").Title!;

    private static string[] AuthorsIn(string value) =>
        [.. Read($"@article{{k, author = {{{value}}}}}").Authors.Select(author => author.ToString())];

    // As publishers' and arXiv's own buttons write them.

    [Fact]
    public void ReadAReferenceFromAPhysicsJournal()
    {
        var reference = Read(
            """
            @article{PhysRevLett.45.494,
              title = {New Method for High-Accuracy Determination of the Fine-Structure Constant Based on Quantized Hall Resistance},
              author = {Klitzing, K. v. and Dorda, G. and Pepper, M.},
              journal = {Phys. Rev. Lett.},
              volume = {45},
              issue = {6},
              pages = {494--497},
              numpages = {0},
              year = {1980},
              month = {Aug},
              publisher = {American Physical Society},
              doi = {10.1103/PhysRevLett.45.494},
              url = {https://link.aps.org/doi/10.1103/PhysRevLett.45.494}
            }
            """);

        Assert.StartsWith("New Method for High-Accuracy", reference.Title);
        Assert.Equal(["K. v. Klitzing", "G. Dorda", "M. Pepper"], reference.Authors.Select(author => author.ToString()));
        Assert.False(reference.HasMoreAuthors);
        Assert.Equal("1980", reference.Year);
        Assert.Equal("Phys. Rev. Lett.", reference.PublishedIn);
    }

    [Fact]
    public void ReadAReferenceFromArXiv()
    {
        var reference = Read(
            """
            @misc{vaswani2023attention,
                  title={Attention Is All You Need},
                  author={Ashish Vaswani and Noam Shazeer and others},
                  year={2023},
                  eprint={1706.03762},
                  archivePrefix={arXiv},
                  primaryClass={cs.CL}
            }
            """);

        Assert.Equal("Attention Is All You Need", reference.Title);
        Assert.Equal(["Ashish Vaswani", "Noam Shazeer"], reference.Authors.Select(author => author.ToString()));
        Assert.True(reference.HasMoreAuthors);
        Assert.Null(reference.PublishedIn);
    }

    [Fact]
    public void ReadNewerFieldNames()
    {
        var reference = Read("@article{k, date = {2024-03-01}, journaltitle = {Nature}}");

        Assert.Equal("2024", reference.Year);
        Assert.Equal("Nature", reference.PublishedIn);
    }

    // The shape

    [Theory]
    [InlineData("{Edge transport}")]
    [InlineData("\"Edge transport\"")]
    [InlineData("{{Edge} transport}")]
    [InlineData("{Edge\n      transport}")]
    [InlineData("\"Edge \" # {transport}")]
    [InlineData("\"{Edge} transport\"")]
    public void ReadEveryWayToWriteAValue(string value) =>
        Assert.Equal("Edge transport", TitleIn(value));

    [Theory]
    [InlineData("@ARTICLE{k, TITLE = {T}, Year = 2024,}")]
    [InlineData("@article ( k, title = \"T\", year = 2024 )")]
    [InlineData("@article{title={T},year={2024}}")]
    [InlineData("From me@example.org:\n@comment{title = {No}} @preamble{\"x\"}\n@book{k,title={T},year=2024}")]
    [InlineData("@article{k,title={T},year={2024}} @article{l,title={Second},year={1999}}")]
    [InlineData("@article{k, title = {T}, year = {2024")]
    public void ReadTheFirstReferenceHoweverItIsLaidOut(string text)
    {
        Assert.Equal("T", Read(text).Title);
        Assert.Equal("2024", Read(text).Year);
    }

    [Fact]
    public void KnowTheStringsDefinedBeforeIt() =>
        Assert.Equal(
            "Physical Review Letters",
            Read("@string{prl = \"Physical Review Letters\"} @article{k, journal = PRL}").PublishedIn);

    [Theory]
    [InlineData("")]
    [InlineData("Edge transport, Author 2024")]
    [InlineData("me@example.org")]
    [InlineData("@")]
    [InlineData("@{}")]
    [InlineData("@article")]
    [InlineData("@article{")]
    [InlineData("TY  - JOUR\nTI  - Edge transport\nER  -")]
    public void SayWhenThereIsNoReference(string text) =>
        Assert.Null(BibTeXReference.Read(text));

    [Fact]
    public void LeaveEmptyWhatIsMissing()
    {
        var reference = Read("@article{k, title = {}}");

        Assert.Null(reference.Title);
        Assert.Empty(reference.Authors);
        Assert.Null(reference.Year);
    }

    // Whatever is cut off, wherever, nothing throws and nothing runs on.
    [Fact]
    public void SurviveAReferenceCutOffAnywhere()
    {
        const string whole = "@string{a = \"b\"} @article{k, title = {{\\\"O}n \\'{\\i} $x_{1}$} # a, author = {van der Waals, Jr, J. D. and {\\AA}ngstr{\\\"o}m}, year = 1980}";

        for (var length = 0; length <= whole.Length; length++)
            _ = BibTeXReference.Read(whole[..length]);
    }

    // Names

    [Theory]
    [InlineData("Einstein, Albert", "Albert", "Einstein")]
    [InlineData("Albert Einstein", "Albert", "Einstein")]
    [InlineData("van der Waals, J. D.", "J. D.", "van der Waals")]
    [InlineData("Johannes Diderik van der Waals", "Johannes Diderik", "van der Waals")]
    [InlineData("King, Jr., Martin Luther", "Martin Luther", "King Jr.")]
    [InlineData("{The ATLAS Collaboration}", "", "The ATLAS Collaboration")]
    [InlineData("The LIGO Scientific Collaboration", "", "The LIGO Scientific Collaboration")]
    [InlineData("the Virgo Collaboration", "", "the Virgo Collaboration")]
    [InlineData("Plato", "", "Plato")]
    public void TellAFamilyNameFromTheRest(string typed, string first, string last) =>
        Assert.Equal(
            new PersonName(first, last), Assert.Single(Read($"@misc{{k, author = {{{typed}}}}}").Authors));

    [Fact]
    public void SplitAuthorsOnlyBetweenThem() =>
        Assert.Equal(
            ["A. Anderson", "Research and Development", "B. Brand"],
            AuthorsIn("Anderson, A.\n  and {Research and Development} AND Brand, B."));

    // LaTeX

    [Theory]
    [InlineData("{Schr{\\\"o}dinger}", "Schrödinger")]
    [InlineData("{Schr\\\"odinger}", "Schrödinger")]
    [InlineData("{Schr\\\"{o}dinger}", "Schrödinger")]
    [InlineData("{{\\AA}ngstr\\\"om}", "Ångström")]
    [InlineData("{Pok\\'{e}mon \\v{C}erenkov Fran\\c{c}ois \\'{\\i}}", "Pokémon Čerenkov François í")]
    [InlineData("{S{\\o}ren and {\\L}ukasz}", "Søren and Łukasz")]
    [InlineData("{Gauß \\ss}", "Gauß ß")]
    [InlineData("{Black \\& White: 5\\% of \\emph{all} \\textbf{cases}}", "Black & White: 5% of all cases")]
    [InlineData("{pp.~4--5 --- ``quoted''}", "pp. 4–5 — “quoted”")]
    [InlineData("{a\\\\b}", "a b")]
    public void WriteLaTeXAsWords(string value, string expected) =>
        Assert.Equal(expected, TitleIn(value));

    [Theory]
    [InlineData("{Order in $\\alpha$-RuCl$_{3}$}", "Order in $\\alpha$-RuCl$_{3}$")]
    [InlineData("{Heat in $\\ensuremath{\\alpha}\\text{\\ensuremath{-}}{\\mathrm{RuCl}}_{3}$}",
        "Heat in ${\\alpha}\\text{{-}}{\\mathrm{RuCl}}_{3}$")]
    [InlineData("{Costs $5}", "Costs $5")]
    public void KeepFormulas(string value, string expected) =>
        Assert.Equal(expected, TitleIn(value));
}
