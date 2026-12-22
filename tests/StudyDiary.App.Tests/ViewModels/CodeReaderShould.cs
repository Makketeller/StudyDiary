// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.RegularExpressions;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class CodeReaderShould
{
    // In these, «k:for» is a keyword, «t:"a"» text, «n:1» a number and
    // «c:# a» a comment.

    [Theory]
    [InlineData("«k:def» f(x: int) -> str:  «c:# if so»")]
    [InlineData("«k:async» «k:def» g(): «k:await» h(x.if_)")]
    [InlineData("s = «t:f\"a {x} # no\"» + «t:'it\\'s'» + «t:rb'\\d'»")]
    [InlineData("«t:\"\"\"Doc \"for\"\n# if\"\"\"»\n«k:return» «k:None»")]
    [InlineData("x1 = «n:0xFF» + «n:1.5e-3» + «n:1_000» + «n:3j» + «n:.5» + iffy + x_if")]
    [InlineData("«k:match» x:\n    «k:case» P(x=«n:0»): «k:pass»\n    «k:case» _:")]
    [InlineData("match = re.match(p, s)\nmatch.group(«n:1»)\nd[case]")]
    public void ColourPython(string marked) => AssertColours("python", marked);

    [Theory]
    [InlineData("«k:function» y = f(x) «c:% for all x»")]
    [InlineData("y = x' * x.' + A(«n:1»,:)' + [a' b'] + c{«n:2»}' + z'';")]
    [InlineData("s = «t:'it''s 5%'»; t = «t:\"a % \"\"b\"\"\"»; disp(«t:'if'»)")]
    [InlineData("«c:%{\nfor a while\n%}»\n«k:if» x ~= «n:1e3», y = «n:1»./x; «k:end»")]
    [InlineData("a = [«n:1», «c:... the first»\n «n:2»];")]
    [InlineData("«k:classdef» P\n  «k:properties» (Access = private)\n  «k:end»\n«k:end»")]
    [InlineData("properties = methods(p);")]
    public void ColourMatlab(string marked) => AssertColours("matlab", marked);

    [Theory]
    [InlineData("«c:/// <summary>if</summary>»\n«k:public» «k:sealed» «k:record» P(«k:int» X);")]
    [InlineData("«k:var» s = «t:$\"a {x} // no\"»; «k:char» c = «t:'\"'»; «c:/* a\nfor */» «k:return»;")]
    [InlineData("«k:string» p = «t:@\"c:\\\"», q = «t:$@\"say \"\"if\"\"\"»;")]
    [InlineData("«k:var» r = «t:$$\"\"\"raw \"for\"\n{{x}} \"\"\"»; «c:// so»")]
    [InlineData("«n:1».ToString(); xs[«n:1»..«n:5»]; [..«k:new» T[«n:3»]]; «n:2.5f»")]
    [InlineData("@class.@default = x.when;")]
    [InlineData("«k:#if» DEBUG\n«k:#endif»")]
    public void ColourCSharp(string marked) => AssertColours("c#", marked);

    [Theory]
    [InlineData("c++", "«k:#include» <map>\n«k:const» «k:int» n = «n:1'000»; «k:auto» r = «t:R\"x(a )\" // \")x\"»;")]
    [InlineData("java", "«k:final» String s = «t:\"\"\"\n  \"if\"\n  \"\"\"»; «c:// for»")]
    [InlineData("ts", "«k:type» A = {type: «t:`a\n${b}`»}; f(...«k:new» B()); xs.of(«n:1»)")]
    [InlineData("julia", "«c:#= a\nfor =#» «k:mutable» «k:struct» P «k:end»; x' * «t:'\\n'» + y[«k:end»]'")]
    [InlineData("r", "f <- «k:function»(x) «k:if» (is.na(x)) «k:NULL» «k:else» «n:1L» «c:# if»")]
    public void ColourTheOthers(string language, string marked) => AssertColours(language, marked);

    [Theory]
    [InlineData("python", "x = «t:'open»\n«k:for»")]
    [InlineData("python", "«t:\"\"\"open\nfor»")]
    [InlineData("c#", "«c:/* open\nfor»")]
    [InlineData("matlab", "x = [«t:'open»\n«k:for»")]
    [InlineData("matlab", "«c:%{\nfor»")]
    public void ColourWhatIsStillBeingTyped(string language, string marked) => AssertColours(language, marked);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("pseudocode")]
    public void LeaveCodeInNoKnownLanguagePlain(string? language) =>
        Assert.Equal([new CodePiece("for x in 1: # a")], CodeReader.Read("for x in 1: # a", language));

    [Theory]
    [InlineData("Python")]
    [InlineData("MATLAB")]
    [InlineData("CSharp")]
    public void KnowALanguageWhateverItsCapitals(string language) =>
        Assert.Contains(CodeReader.Read("for", language), piece => piece.Kind == CodeKind.Keyword);

    // An entry must never lose a letter, or hold up the window, whatever is
    // called code in it.
    [Theory]
    [InlineData("'")]
    [InlineData("\"")]
    [InlineData("\"\"\"")]
    [InlineData("/*")]
    [InlineData("%{\n")]
    [InlineData("\\")]
    [InlineData("match ")]
    [InlineData("«R\"(")]
    [InlineData("1.'_")]
    [InlineData(" \t")]
    public void GiveBackEveryLetterOfALongMess(string mess)
    {
        var code = string.Concat(Enumerable.Repeat(mess, 5_000)) + "\nå = π₂ 🙂";

        Assert.All(
            ["python", "matlab", "c#", "c++", "java", "js", "julia", "r"],
            language => Assert.Equal(code, string.Concat(CodeReader.Read(code, language).Select(piece => piece.Text))));
    }

    private static void AssertColours(string language, string marked)
    {
        var pieces = CodeReader.Read(Unmarked(marked), language);

        Assert.Equal(marked, string.Concat(pieces.Select(Mark)));
    }

    private static string Mark(CodePiece piece) => piece.Kind switch
    {
        CodeKind.Keyword => $"«k:{piece.Text}»",
        CodeKind.Text => $"«t:{piece.Text}»",
        CodeKind.Number => $"«n:{piece.Text}»",
        CodeKind.Comment => $"«c:{piece.Text}»",
        _ => piece.Text,
    };

    private static string Unmarked(string marked) =>
        Regex.Replace(marked, "«[ktnc]:|»", "");
}
