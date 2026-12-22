// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float LargestSpace = 32;
    private const float SmallestHeight = 16;
    private const float LargestHeight = 48;
    private const float LargestLineWidth = 4;
    private const float LargestRadius = 16;
    private const float SmallestIcon = 8;
    private const float LargestIcon = 32;

    private static readonly UiFormOptions UiSettingsFormOptions = new() { LabelWidth = 88 };

    private static void ShowUiSettings()
    {
        ref var settings = ref Ui.Settings;
        var defaults = UiSettings.CreateDefault();
        _text.Clear();
        Ui.BeginForm(UiSettingsFormOptions);
        ShowSpaces(ref settings, defaults);
        ShowHeights(ref settings, defaults);
        ShowLines(ref settings, defaults);
        ShowIcons(ref settings, defaults);
        Ui.EndForm();
        ShowUiSettingsButtons(ref settings);
    }

    private static void ShowSpaces(ref UiSettings settings, in UiSettings defaults)
    {
        var options = new UiNumberScrubberOptions { Maximum = LargestSpace };
        ShowUiSetting(
            "Space1"u8,
            ref settings.Space1,
            defaults.Space1,
            options);
        ShowUiSetting(
            "Space2"u8,
            ref settings.Space2,
            defaults.Space2,
            options);
        ShowUiSetting(
            "Space3"u8,
            ref settings.Space3,
            defaults.Space3,
            options);
        ShowUiSetting(
            "Space4"u8,
            ref settings.Space4,
            defaults.Space4,
            options);
        ShowUiSetting(
            "LabelGap"u8,
            ref settings.LabelGap,
            defaults.LabelGap,
            options);
    }

    private static void ShowHeights(ref UiSettings settings, in UiSettings defaults)
    {
        var options = new UiNumberScrubberOptions
        {
            Minimum = SmallestHeight,
            Maximum = LargestHeight
        };
        ShowUiSetting(
            "RowHeight"u8,
            ref settings.RowHeight,
            defaults.RowHeight,
            options);
        ShowUiSetting(
            "HeaderHeight"u8,
            ref settings.HeaderHeight,
            defaults.HeaderHeight,
            options);
    }

    private static void ShowLines(ref UiSettings settings, in UiSettings defaults)
    {
        var widthOptions = new UiNumberScrubberOptions { Maximum = LargestLineWidth };
        ShowUiSetting(
            "BorderWidth"u8,
            ref settings.BorderWidth,
            defaults.BorderWidth,
            widthOptions);
        ShowUiSetting(
            "FocusWidth"u8,
            ref settings.FocusWidth,
            defaults.FocusWidth,
            widthOptions);
        var radiusOptions = new UiNumberScrubberOptions { Maximum = LargestRadius };
        ShowUiSetting(
            "RadiusSmall"u8,
            ref settings.RadiusSmall,
            defaults.RadiusSmall,
            radiusOptions);
        ShowUiSetting(
            "RadiusMedium"u8,
            ref settings.RadiusMedium,
            defaults.RadiusMedium,
            radiusOptions);
        ShowUiSetting(
            "RadiusLarge"u8,
            ref settings.RadiusLarge,
            defaults.RadiusLarge,
            radiusOptions);
    }

    private static void ShowIcons(ref UiSettings settings, in UiSettings defaults)
    {
        var options = new UiNumberScrubberOptions
        {
            Minimum = SmallestIcon,
            Maximum = LargestIcon
        };
        ShowUiSetting(
            "Icon"u8,
            ref settings.Icon,
            defaults.Icon,
            options);
        ShowUiSetting(
            "Chevron"u8,
            ref settings.Chevron,
            defaults.Chevron,
            options);
    }

    private static void ShowUiSetting(
        ReadOnlySpan<byte> name,
        ref float value,
        float defaultValue,
        in UiNumberScrubberOptions options)
    {
        _ = Ui.NumberScrubber(
            name,
            ref value,
            options);
        if (value != defaultValue)
        {
            _ = _text.AppendFormat("{0} = {1}, was {2}\n"u8, name, value, defaultValue);
        }
    }

    private static void ShowUiSettingsButtons(ref UiSettings settings)
    {
        var options = new UiButtonOptions { IsDisabled = _text.IsEmpty };
        if (Ui.Button("Copy Changes"u8, options))
        {
            Display.Copy(_text.AsUtf8());
        }

        Ui.SameLine();
        if (Ui.Button("Reset"u8, options))
        {
            settings = UiSettings.CreateDefault();
        }
    }
}
