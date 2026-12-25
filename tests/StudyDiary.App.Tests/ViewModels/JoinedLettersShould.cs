// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class JoinedLettersShould
{
    private static string Read(string line)
    {
        var page = new PageWriter().Line(line, 50, 100);
        return page.Read().Read(new TextRange(0, line.Length));
    }

    [Theory]
    // As Firefox saves arXiv 1002.3895.
    [InlineData("the di\uE006erence (de\uE007ned on a torus) can be classi\uE007ed",
        "the difference (defined on a torus) can be classified")]
    // The same signs are other letters in another font.
    [InlineData("the e\uE000ect at \uE001rst", "the effect at first")]
    [InlineData("a magnetic \uE008ux, brie\uE008y", "a magnetic flux, briefly")]
    [InlineData("a di\uE009cult and ine\uE009cient way", "a difficult and inefficient way")]
    [InlineData("cards are shu\uE00Aed", "cards are shuffled")]
    // Times, which has two of them at other places.
    [InlineData("the \u00AErst \u00AFow", "the first flow")]
    public void TellThemByTheWordsTheyStandIn(string line, string text) => Assert.Equal(text, Read(line));

    [Fact]
    public void TellThoseInARareWordByTheOthersOnThePage() =>
        Assert.Equal("Semenoff saw a different effect", Read("Semeno\uE006 saw a di\uE006erent e\uE006ect"));

    [Fact]
    public void ReadAWordThatALineBreaks()
    {
        var text = new PageWriter().Lines(50, 100, "The surface of the film re¬", "\uE008ects all of the light").Read();

        Assert.Single(text.Find("reflects"));
    }

    [Theory]
    [InlineData("a step \uE001t and \uE001x")]
    [InlineData("q\u00AFq and c\u00AFu")]
    [InlineData("Inse\u00AE and \u00AE")]
    [InlineData("\uE006 xqz\uE006zq")]
    public void LeaveWhatMakesNoWord(string line) => Assert.Equal(line, Read(line));

    [Fact]
    public void KeepTheFontsOfAPageApart()
    {
        var letters = new PageLetter[]
        {
            new('\uE000', default, 0, Font: 1), new('r', default, 0), new('s', default, 0), new('t', default, 0),
            new(' ', default, 0),
            new('\uE000', default, 0, Font: 2), new('u', default, 0), new('x', default, 0),
        };

        Assert.Equal(
            "\uFB01rst \uFB02ux", string.Concat(JoinedLetters.PutIn([.. letters]).Select(letter => letter.Character)));
    }
}
