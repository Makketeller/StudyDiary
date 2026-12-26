// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// Hands each theme's colours to Avalonia, once for all of them at startup;
/// after that, changing theme is changing one property (ARCHITECTURE).
/// Views ask for a role, such as "Ink". Avalonia's own controls ask for names
/// of their own, so those are given the same colours here, and a control
/// nobody styled still fits the theme.
/// </summary>
internal static class ThemeColours
{
    // Avalonia's names, by the role that fills them. A name missing here
    // falls back to the plain dark or light look.
    private static readonly string[] AvaloniaPage = ["ExpanderContentBackground"];

    private static readonly string[] AvaloniaLine =
    [
        "ButtonBorderBrush", "ButtonBorderBrushPointerOver", "ButtonBorderBrushPressed",
        "ButtonBorderBrushDisabled",
        "TextControlBorderBrush", "TextControlBorderBrushDisabled",
        "ExpanderHeaderBorderBrush", "ExpanderHeaderBorderBrushPointerOver",
        "ExpanderHeaderBorderBrushPressed", "ExpanderContentBorderBrush",
        "MenuFlyoutPresenterBorderBrush", "FlyoutBorderThemeBrush", "ToolTipBorderBrush",
        "ComboBoxBorderBrush", "ComboBoxBorderBrushPointerOver", "ComboBoxBorderBrushPressed",
        "ToggleButtonBorderBrush", "ToggleButtonBorderBrushPointerOver",
        "ToggleButtonBorderBrushPressed", "CalendarDatePickerBorderBrush",
        "CalendarDatePickerBorderBrushPointerOver", "CalendarDatePickerBorderBrushPressed",
        "ComboBoxDropDownBorderBrush", "CalendarViewBorderBrush",
        "SliderTrackFill", "SliderTrackFillPointerOver", "SliderTrackFillPressed",
    ];

    private static readonly string[] AvaloniaInk =
    [
        "SystemControlForegroundBaseHighBrush", "SystemControlHighlightAltBaseHighBrush",
        "ButtonForeground", "ButtonForegroundPointerOver", "ButtonForegroundPressed",
        "TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused",
        "ExpanderHeaderForeground", "ExpanderHeaderForegroundPointerOver",
        "ExpanderHeaderForegroundPressed",
        "MenuFlyoutItemForeground", "MenuFlyoutItemForegroundPointerOver",
        "MenuFlyoutItemForegroundPressed", "ToolTipForeground",
        "ComboBoxForeground", "ComboBoxForegroundFocused", "ComboBoxForegroundFocusedPressed",
        "ComboBoxItemForeground", "ComboBoxItemForegroundPointerOver",
        "ComboBoxItemForegroundPressed", "ComboBoxItemForegroundSelected",
        "ComboBoxItemForegroundSelectedPointerOver", "ComboBoxItemForegroundSelectedPressed",
        "ToggleButtonForeground", "ToggleButtonForegroundPointerOver",
        "ToggleButtonForegroundPressed", "CheckBoxForegroundChecked",
        "CheckBoxForegroundCheckedPointerOver", "CheckBoxForegroundCheckedPressed",
        "CheckBoxForegroundUnchecked", "CheckBoxForegroundUncheckedPointerOver",
        "CheckBoxForegroundUncheckedPressed", "CalendarDatePickerForeground",
        "CalendarDatePickerTextForeground", "CalendarDatePickerTextForegroundSelected",
        "CalendarViewForeground", "CalendarViewCalendarItemForeground",
        "CalendarViewNavigationButtonForegroundPointerOver",
        "CalendarViewNavigationButtonForegroundPressed",
    ];

    private static readonly string[] AvaloniaMuted =
    [
        "ButtonForegroundDisabled", "AccentButtonForegroundDisabled",
        "TextControlForegroundDisabled",
        "TextControlPlaceholderForeground", "TextControlPlaceholderForegroundPointerOver",
        "TextControlPlaceholderForegroundFocused", "TextControlBorderBrushPointerOver",
        "ExpanderChevronForeground", "ExpanderChevronForegroundPointerOver",
        "ExpanderChevronForegroundPressed", "MenuFlyoutItemForegroundDisabled",
        "MenuFlyoutItemKeyboardAcceleratorTextForeground",
        "ComboBoxDropDownGlyphForeground", "ComboBoxDropDownGlyphForegroundFocused",
        "ComboBoxDropDownGlyphForegroundFocusedPressed", "ComboBoxPlaceHolderForeground",
        "CheckBoxCheckBackgroundStrokeUnchecked",
        "CheckBoxCheckBackgroundStrokeUncheckedPointerOver",
        "CheckBoxCheckBackgroundStrokeUncheckedPressed",
        "CalendarDatePickerCalendarGlyphForeground", "CalendarViewOutOfScopeForeground",
    ];

    private static readonly string[] AvaloniaAccent =
    [
        "AccentButtonBackground", "AccentButtonBackgroundPointerOver",
        "AccentButtonBackgroundPressed", "AccentButtonBorderBrush",
        "AccentButtonBorderBrushPointerOver", "AccentButtonBorderBrushPressed",
        "TextControlBorderBrushFocused", "SystemControlHighlightAccentBrush",
        "SystemControlFocusVisualPrimaryBrush",
        "ToggleButtonForegroundChecked", "ToggleButtonForegroundCheckedPointerOver",
        "ToggleButtonForegroundCheckedPressed", "CheckBoxCheckBackgroundFillChecked",
        "CheckBoxCheckBackgroundFillCheckedPointerOver",
        "CheckBoxCheckBackgroundFillCheckedPressed",
        "CheckBoxCheckBackgroundStrokeCheckedPointerOver",
        "CheckBoxCheckBackgroundStrokeCheckedPressed", "ComboBoxBackgroundBorderBrushFocused",
        "SliderTrackValueFill", "SliderTrackValueFillPointerOver", "SliderTrackValueFillPressed",
        "SliderThumbBackground", "SliderThumbBackgroundPointerOver", "SliderThumbBackgroundPressed",
        "CalendarViewTodayForeground", "CalendarViewSelectedBorderBrush",
        "CalendarViewSelectedHoverBorderBrush", "CalendarViewSelectedPressedBorderBrush",
    ];

    private static readonly string[] AvaloniaOnAccent =
    [
        "AccentButtonForeground", "AccentButtonForegroundPointerOver",
        "AccentButtonForegroundPressed",
        "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver",
        "CheckBoxCheckGlyphForegroundCheckedPressed",
    ];

    private static readonly string[] AvaloniaSoft =
    [
        "ButtonBackgroundPointerOver", "ButtonBackgroundPressed",
        "AccentButtonBackgroundDisabled", "AccentButtonBorderBrushDisabled",
        "TextControlSelectionHighlightColor",
        "SystemControlHighlightListAccentLowBrush", "SystemControlHighlightListAccentMediumBrush",
        "SystemControlHighlightListAccentHighBrush", "SystemControlHighlightListMediumBrush",
        "ExpanderHeaderBackgroundPointerOver", "ExpanderHeaderBackgroundPressed",
        "MenuFlyoutItemBackgroundPointerOver", "MenuFlyoutItemBackgroundPressed",
        "ToggleButtonBackgroundPointerOver", "ToggleButtonBackgroundPressed",
        "ToggleButtonBackgroundChecked", "ToggleButtonBackgroundCheckedPointerOver",
        "ToggleButtonBackgroundCheckedPressed", "ToggleButtonBorderBrushChecked",
        "ToggleButtonBorderBrushCheckedPointerOver", "ToggleButtonBorderBrushCheckedPressed",
        "ComboBoxItemBackgroundSelected", "ComboBoxItemBackgroundSelectedPointerOver",
        "ComboBoxItemBackgroundSelectedPressed", "ComboBoxItemBackgroundPointerOver",
        "ComboBoxItemBackgroundPressed",
    ];

    private static readonly string[] AvaloniaSide =
        ["SystemControlHighlightListLowBrush", "TextControlBackgroundDisabled"];

    private static readonly string[] AvaloniaCard =
    [
        "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused",
        "ExpanderHeaderBackground", "MenuFlyoutPresenterBackground", "FlyoutPresenterBackground",
        "ToolTipBackground",
        "ComboBoxBackground", "ComboBoxBackgroundPointerOver", "ComboBoxBackgroundPressed",
        "CalendarDatePickerBackground", "CalendarDatePickerBackgroundPointerOver",
        "CalendarDatePickerBackgroundPressed", "ComboBoxBackgroundUnfocused",
        "CalendarDatePickerBackgroundFocused", "ComboBoxDropDownBackground",
        "CalendarViewBackground", "CalendarViewOutOfScopeBackground",
        "CalendarViewCalendarItemRevealBackground", "CalendarViewCalendarItemRevealBorderBrush",
        "CalendarViewNavigationButtonBackground", "CalendarViewNavigationButtonBorderBrush",
    ];

    private static readonly string[] AvaloniaTransparent =
    [
        "ButtonBackground", "ButtonBackgroundDisabled", "ToggleButtonBackground", "ExpanderChevronBackground",
        "ExpanderChevronBackgroundPointerOver", "ExpanderChevronBackgroundPressed",
    ];

    // Each theme is a variant of Avalonia's own dark or light, which answers
    // for every name not given above.
    private static readonly Dictionary<Theme, ThemeVariant> Variants = Theme.All.ToDictionary(
        theme => theme,
        theme => new ThemeVariant(theme.Name, theme.IsDark ? ThemeVariant.Dark : ThemeVariant.Light));

    /// <summary>Adds every theme's colours to the app's resources.</summary>
    public static void AddTo(Application app)
    {
        foreach (var (theme, variant) in Variants)
            app.Resources.ThemeDictionaries[variant] = ColoursOf(theme);
    }

    public static ThemeVariant VariantOf(Theme theme) => Variants[theme];

    /// <summary>The theme that is drawn in, for a picture that mixes its colours.</summary>
    public static Theme ThemeOf(ThemeVariant variant) => Theme.Named(variant.Key as string);

    private static ResourceDictionary ColoursOf(Theme theme)
    {
        var colours = new ResourceDictionary
        {
            // Placeholders are in Muted already; fading them too would take
            // them below the contrast every theme promises.
            ["TextControlPlaceholderOpacity"] = 1.0,
            ["SystemAccentColor"] = Color.Parse(theme.Accent),
        };

        Fill("Page", theme.Page, AvaloniaPage);
        Fill("Side", theme.Side, AvaloniaSide);
        Fill("Line", theme.Line, AvaloniaLine);
        Fill("Ink", theme.Ink, AvaloniaInk);
        Fill("Muted", theme.Muted, AvaloniaMuted);
        Fill("Accent", theme.Accent, AvaloniaAccent);
        Fill("OnAccent", theme.OnAccent, AvaloniaOnAccent);
        Fill("Soft", theme.Soft, AvaloniaSoft);
        Fill("Card", theme.Card, AvaloniaCard);
        Fill("Ring", theme.Ring, []);
        Fill("CodeKeyword", theme.Code.Keyword, []);
        Fill("CodeText", theme.Code.Text, []);
        Fill("CodeNumber", theme.Code.Number, []);
        foreach (var name in AvaloniaTransparent)
            colours[name] = Brushes.Transparent;

        return colours;

        void Fill(string role, string colour, string[] avaloniaNames)
        {
            var brush = new SolidColorBrush(Color.Parse(colour));
            colours[role] = brush;
            foreach (var name in avaloniaNames)
                colours[name] = brush;
        }
    }
}
