// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Interactivity;
using StudyDiary.App.Views;

namespace StudyDiary.App.Tests;

public class SpokenNamesShould
{
    static SpokenNamesShould() => SpokenNames.ComeFromTheText();

    [Fact]
    public void BeTheTextBesideAnIcon() =>
        Assert.Equal("New entry", NameOf(AButton(new Border(), new TextBlock { Text = "New entry" })));

    [Fact]
    public void PassOverWhatIsMuted()
    {
        var aside = new TextBlock { Text = "1 minute", Classes = { "muted" } };

        Assert.Equal("Quick start", NameOf(AButton(aside, new TextBlock { Text = "Quick start" })));
    }

    [Fact]
    public void ChangeWithTheText()
    {
        var text = new TextBlock { Text = "Back to page 3" };
        var button = AButton(text);
        Load(button);

        text.Text = "Back to page 7";

        Assert.Equal("Back to page 7", NameOf(button));
    }

    [Fact]
    public void LeaveANameThatWasGiven()
    {
        var button = AButton(new TextBlock { Text = "B" });
        AutomationProperties.SetName(button, "Bold");

        Assert.Equal("Bold", NameOf(button));
    }

    [Fact]
    public void BeTheTextOfARow() =>
        Assert.Equal("Edge states", NameOf(new ListBoxItem { Content = APanel(new TextBlock { Text = "Edge states" }) }));

    private static Button AButton(params Control[] parts) => new() { Content = APanel(parts) };

    private static StackPanel APanel(params Control[] parts)
    {
        var panel = new StackPanel();
        panel.Children.AddRange(parts);
        return panel;
    }

    private static void Load(Control control) => control.RaiseEvent(new RoutedEventArgs(Control.LoadedEvent));

    private static string NameOf(Control control)
    {
        Load(control);
        return ControlAutomationPeer.CreatePeerForElement(control).GetName();
    }
}
