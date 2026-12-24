// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text;

namespace StudyDiary.Domain.Papers;

/// <summary>
/// Reads the shape of BibTeX: <c>@article{key, name = value, …}</c>, where a
/// value is in braces, in quotes, a number or the name of a <c>@string</c>,
/// and several are joined with #. What the values say is
/// <see cref="BibTeXReference"/>'s to know.
/// </summary>
internal sealed class BibTeXFields
{
    private static readonly Dictionary<string, string> Months = new(StringComparer.OrdinalIgnoreCase)
    {
        ["jan"] = "January", ["feb"] = "February", ["mar"] = "March", ["apr"] = "April",
        ["may"] = "May", ["jun"] = "June", ["jul"] = "July", ["aug"] = "August",
        ["sep"] = "September", ["oct"] = "October", ["nov"] = "November", ["dec"] = "December",
    };

    private readonly string _text;
    private readonly Dictionary<string, string> _strings = new(Months, StringComparer.OrdinalIgnoreCase);
    private int _at;

    private BibTeXFields(string text) => _text = text;

    /// <summary>
    /// The fields of the first reference, by name without regard to capitals,
    /// or null when the text holds none. One cut off halfway gives what it has.
    /// </summary>
    public static Dictionary<string, string>? ReadFirst(string text) => new BibTeXFields(text).ReadFirst();

    private Dictionary<string, string>? ReadFirst()
    {
        // Anything outside an @ is a comment.
        while (_text.IndexOf('@', _at) is var start and >= 0)
        {
            _at = start + 1;
            var kind = Name();
            SkipSpace();
            if (kind == "" || !(Take('{') || Take('(')))
                continue;

            switch (kind.ToLowerInvariant())
            {
                case "comment" or "preamble":
                    _at--;
                    _ = Take('{') ? InBraces() : "";
                    break;

                case "string":
                    foreach (var (name, value) in Fields())
                        _strings[name] = value;
                    break;

                default:
                    // The key, up to the first comma, names it for LaTeX only,
                    // and is sometimes left out.
                    var inside = _at;
                    while (!AtEnd && _text[_at] is not (',' or '}' or ')' or '='))
                        _at++;
                    if (!AtEnd && _text[_at] == '=')
                        _at = inside;
                    else if (!Take(','))
                        break;
                    return Fields();
            }
        }

        return null;
    }

    private Dictionary<string, string> Fields()
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        while (true)
        {
            SkipSpace();
            var name = Name();
            SkipSpace();
            if (name == "" || !Take('='))
                return fields;

            // The first one counts, as it does for BibTeX itself.
            fields.TryAdd(name, Value());
            SkipSpace();
            if (!Take(','))
                return fields;
        }
    }

    private string Value()
    {
        var value = new StringBuilder();
        do
        {
            SkipSpace();
            value.Append(Take('{') ? InBraces() : Take('"') ? InQuotes() : NumberOrString());
            SkipSpace();
        }
        while (Take('#'));

        return value.ToString();
    }

    private string InBraces() => UpTo('}');

    private string InQuotes() => UpTo('"');

    // Braces inside a value come in pairs, and a quote inside them is text.
    private string UpTo(char end)
    {
        var start = _at;
        var depth = 0;
        for (; !AtEnd; _at++)
        {
            var c = _text[_at];
            if (c == end && depth == 0)
                return _text[start.._at++];
            if (c == '\\')
                _at++;
            else if (c == '{')
                depth++;
            else if (c == '}')
                depth--;
        }

        _at = _text.Length;
        return _text[start..];
    }

    private string NumberOrString()
    {
        var word = Name();
        return _strings.GetValueOrDefault(word, word);
    }

    private string Name()
    {
        var start = _at;
        while (!AtEnd && !char.IsWhiteSpace(_text[_at]) && !"{}(),=#\"@".Contains(_text[_at]))
            _at++;

        return _text[start.._at];
    }

    private bool AtEnd => _at >= _text.Length;

    private bool Take(char c)
    {
        if (AtEnd || _text[_at] != c)
            return false;

        _at++;
        return true;
    }

    private void SkipSpace()
    {
        while (!AtEnd && char.IsWhiteSpace(_text[_at]))
            _at++;
    }
}
