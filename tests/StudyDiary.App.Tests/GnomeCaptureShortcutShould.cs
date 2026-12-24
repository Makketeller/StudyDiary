// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

public class GnomeCaptureShortcutShould
{
    private const string Program = "/home/me/Apps/Fledge";

    private readonly FakeGsettings _gsettings = new();

    [Theory]
    [InlineData("GNOME", true)]
    [InlineData("ubuntu:GNOME", true)]
    [InlineData("KDE", false)]
    [InlineData("X-Cinnamon", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void BeForDesktopsThatSayTheyAreGnome(string? desktop, bool isGnome) =>
        Assert.Equal(isGnome, GnomeCaptureShortcut.IsFor(desktop));

    [Fact]
    public async Task FindNothingBeforeItIsSet() =>
        Assert.Null(await AShortcut().FindAsync());

    [Fact]
    public async Task FindTheKeysThatWereSet()
    {
        var keys = new ShortcutKeys("F9", Control: true, Alt: true, Shift: true, Super: true);

        await AShortcut().SetAsync(keys);

        Assert.Equal(keys, await AShortcut().FindAsync());
    }

    [Fact]
    public async Task WriteTheKeysAndTheCommandAsGnomeReadsThem()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);

        Assert.Equal("<Control><Alt>n", _gsettings.Own["binding"]);
        Assert.Equal($"'{Program}' --capture", _gsettings.Own["command"]);
    }

    [Fact]
    public async Task ReachAProgramWhoseFolderHasSpacesAndQuotes()
    {
        await AShortcut("/home/me/Ann's apps/Fledge").SetAsync(ShortcutKeys.Suggested);

        Assert.Equal(@"'/home/me/Ann'\''s apps/Fledge' --capture", _gsettings.Own["command"]);
        Assert.NotNull(await AShortcut().FindAsync());
    }

    [Fact]
    public async Task LeaveTheOtherCustomShortcutsAlone()
    {
        _gsettings.Paths.Add("/custom0/");

        await AShortcut().SetAsync(ShortcutKeys.Suggested);
        await AShortcut().SetAsync(new ShortcutKeys("J", Control: true, Alt: true));
        Assert.Equal(2, _gsettings.Paths.Count);

        await AShortcut().RemoveAsync();
        Assert.Equal(["/custom0/"], _gsettings.Paths);
        Assert.Null(await AShortcut().FindAsync());
    }

    [Fact]
    public async Task FindNoKeysOnceSettingsHasTakenThemAway()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);

        _gsettings.Own["binding"] = "";

        Assert.Null(await AShortcut().FindAsync());
    }

    [Fact]
    public async Task FindKeysThatSettingsHasChangedToOnesTheAppWouldNotSet()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);

        _gsettings.Own["binding"] = "<Super>space";

        Assert.Equal(new ShortcutKeys("space", Super: true), await AShortcut().FindAsync());
    }

    [Fact]
    public async Task KnowTheKeysThatGnomeUses()
    {
        _gsettings.All = """
            org.gnome.desktop.wm.keybindings switch-to-workspace-left ['<Super>Page_Up', '<Primary><Alt>n']
            org.gnome.gedit.keybindings something ['<Control><Alt>j']
            """;

        Assert.True(await AShortcut().IsTakenAsync(ShortcutKeys.Suggested));
        // A program's own, which works only in it.
        Assert.False(await AShortcut().IsTakenAsync(new ShortcutKeys("J", Control: true, Alt: true)));
        Assert.False(await AShortcut().IsTakenAsync(new ShortcutKeys("N", Control: true, Shift: true)));
    }

    [Fact]
    public async Task KnowTheKeysOfTheOtherCustomShortcutsButNotCountItsOwn()
    {
        _gsettings.Paths.Add("/custom0/");
        _gsettings.At("/custom0/")["binding"] = "<Ctrl><Alt>t";
        await AShortcut().SetAsync(ShortcutKeys.Suggested);

        Assert.True(await AShortcut().IsTakenAsync(new ShortcutKeys("T", Control: true, Alt: true)));
        Assert.False(await AShortcut().IsTakenAsync(ShortcutKeys.Suggested));
    }

    [Fact]
    public async Task NoticeThatNothingWasKept()
    {
        _gsettings.ForgetsEverything = true;

        await Assert.ThrowsAsync<IOException>(() => AShortcut().SetAsync(ShortcutKeys.Suggested));
    }

    [Fact]
    public async Task FollowAProgramThatHasMoved()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);

        await AShortcut("/new/Fledge").FollowProgramAsync();

        Assert.Equal("'/new/Fledge' --capture", _gsettings.Own["command"]);
        Assert.Equal(ShortcutKeys.Suggested, await AShortcut().FindAsync());
    }

    // The app was called StudyDiary until 0.21.0.
    [Fact]
    public async Task TakeTheNewNameOfTheApp()
    {
        await AShortcut("/old/StudyDiary").SetAsync(ShortcutKeys.Suggested);
        _gsettings.Own["name"] = "StudyDiary quick capture";

        await AShortcut().FollowProgramAsync();

        Assert.Equal("Fledge quick capture", _gsettings.Own["name"]);
    }

    [Fact]
    public async Task NotTurnItselfOnWhenFollowingTheProgram()
    {
        await AShortcut().FollowProgramAsync();

        Assert.Empty(_gsettings.Paths);
    }

    [Fact]
    public async Task SendTheThoughtToTheDiaryItWasSetIn()
    {
        await AShortcut(dataHome: "/try out").SetAsync(ShortcutKeys.Suggested);

        Assert.Equal(
            $"env XDG_DATA_HOME='/try out' '{Program}' --capture", _gsettings.Own["command"]);
        Assert.NotNull(await AShortcut(dataHome: "/try out").FindAsync());
    }

    [Fact]
    public async Task LeaveTheShortcutOfAnotherDiaryAlone()
    {
        await AShortcut(dataHome: "/try").SetAsync(ShortcutKeys.Suggested);
        var command = _gsettings.Own["command"];

        Assert.Null(await AShortcut().FindAsync());
        await AShortcut().FollowProgramAsync();
        Assert.Equal(command, _gsettings.Own["command"]);

        await AShortcut().SetAsync(ShortcutKeys.Suggested);
        Assert.Null(await AShortcut(dataHome: "/try").FindAsync());
    }

    [Fact]
    public async Task SayWhenACopyToTryOutWouldTakeItFromTheRealDiary()
    {
        Assert.False(await AShortcut(dataHome: "/try").IsAnotherDiarysAsync());

        await AShortcut().SetAsync(ShortcutKeys.Suggested);
        Assert.True(await AShortcut(dataHome: "/try").IsAnotherDiarysAsync());
        Assert.False(await AShortcut().IsAnotherDiarysAsync());

        // The other way round the real diary may have it.
        await AShortcut(dataHome: "/try").SetAsync(ShortcutKeys.Suggested);
        Assert.False(await AShortcut().IsAnotherDiarysAsync());
        Assert.False(await AShortcut(dataHome: "/try").IsAnotherDiarysAsync());
    }

    private GnomeCaptureShortcut AShortcut(string program = Program, string? dataHome = null) =>
        new(_gsettings.RunAsync, program, dataHome);

    // Keeps what is set, and writes it back in quotes the way GLib does.
    private sealed class FakeGsettings
    {
        private const string PathOfOwn =
            "/org/gnome/settings-daemon/plugins/media-keys/custom-keybindings/studydiary-capture/";

        private readonly Dictionary<string, Dictionary<string, string>> _shortcuts = [];

        public List<string> Paths { get; private set; } = [];

        public string All { get; set; } = "";

        public bool ForgetsEverything { get; set; }

        public Dictionary<string, string> Own => At(PathOfOwn);

        public Dictionary<string, string> At(string path) =>
            _shortcuts.TryGetValue(path, out var there) ? there : _shortcuts[path] = [];

        public Task<string> RunAsync(IReadOnlyList<string> arguments) =>
            Task.FromResult(Run([.. arguments]));

        private string Run(string[] arguments) => arguments switch
        {
            ["set", ..] when ForgetsEverything => "",
            ["list-recursively"] => All,
            ["get", _, "custom-keybindings"] => Paths.Count == 0
                ? "@as []\n"
                : $"[{string.Join(", ", Paths.Select(path => $"'{path}'"))}]\n",
            ["set", _, "custom-keybindings", var list] => SetPaths(list),
            ["get", var schema, var key] => Written(At(PathIn(schema)).GetValueOrDefault(key, "")),
            ["set", var schema, var key, var value] => Set(PathIn(schema), key, value),
            ["reset-recursively", var schema] => Reset(PathIn(schema)),
            _ => throw new ArgumentException(string.Join(' ', arguments)),
        };

        private static string PathIn(string schema) => schema[(schema.IndexOf(':') + 1)..];

        private static string Written(string value)
        {
            var quote = value.Contains('\'') && !value.Contains('"') ? "\"" : "'";
            return quote + value.Replace(@"\", @"\\").Replace(quote, @"\" + quote) + quote + "\n";
        }

        private string SetPaths(string list)
        {
            Paths = [.. list.Trim('[', ']').Split(", ", StringSplitOptions.RemoveEmptyEntries)
                .Select(path => path.Trim('\''))];
            return "";
        }

        private string Set(string path, string key, string value)
        {
            At(path)[key] = value[1..^1].Replace(@"\'", "'").Replace(@"\\", @"\");
            return "";
        }

        private string Reset(string path)
        {
            _shortcuts.Remove(path);
            return "";
        }
    }
}
