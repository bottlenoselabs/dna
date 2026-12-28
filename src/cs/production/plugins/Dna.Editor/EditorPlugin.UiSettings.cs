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

    private const float LargestColorPart = 255;
    private const int UiChangesCapacity = 2048;

    private static readonly EditorUiFormOptions UiSettingsFormOptions = new() { LabelWidth = 120 };

    private static void ShowUiSettings()
    {
        ref var settings = ref Ui.Settings;
        var defaults = UiSettings.CreateDefault();
        ShowUiSettingsButtons(ref settings);
        State.UiChanges.Clear();
        EditorUi.BeginForm(UiSettingsFormOptions);
        ShowSpaces(ref settings, defaults);
        ShowHeights(ref settings, defaults);
        ShowLines(ref settings, defaults);
        ShowIcons(ref settings, defaults);
        EditorUi.Separator();
        ShowSurfaceColors(ref settings.Colors, defaults.Colors);
        ShowStateColors(ref settings.Colors, defaults.Colors);
        ShowAxisColors(ref settings.Colors, defaults.Colors);
        ShowStatusColors(ref settings.Colors, defaults.Colors);
        EditorUi.EndForm();
    }

    private static void ShowSpaces(ref UiSettings settings, in UiSettings defaults)
    {
        var options = new EditorUiNumberScrubberOptions { Maximum = LargestSpace };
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
        var options = new EditorUiNumberScrubberOptions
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
        var widthOptions = new EditorUiNumberScrubberOptions { Maximum = LargestLineWidth };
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
        var radiusOptions = new EditorUiNumberScrubberOptions { Maximum = LargestRadius };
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
        var options = new EditorUiNumberScrubberOptions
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
        in EditorUiNumberScrubberOptions options)
    {
        _ = EditorUi.NumberScrubber(
            name,
            ref value,
            options);
        if (value != defaultValue)
        {
            _ = State.UiChanges.AppendFormat("{0} = {1}, was {2}\n"u8, name, value, defaultValue);
        }
    }

    private static void ShowSurfaceColors(ref UiColorSettings colors, in UiColorSettings defaults)
    {
        ShowUiColor("BackgroundViewport"u8, ref colors.BackgroundViewport, defaults.BackgroundViewport);
        ShowUiColor("BackgroundPanel"u8, ref colors.BackgroundPanel, defaults.BackgroundPanel);
        ShowUiColor("BackgroundRaised"u8, ref colors.BackgroundRaised, defaults.BackgroundRaised);
        ShowUiColor("Divider"u8, ref colors.Divider, defaults.Divider);
        ShowUiColor("BorderStrong"u8, ref colors.BorderStrong, defaults.BorderStrong);
        ShowUiColor("Text"u8, ref colors.Text, defaults.Text);
        ShowUiColor("TextMuted"u8, ref colors.TextMuted, defaults.TextMuted);
        ShowUiColor("Scrim"u8, ref colors.Scrim, defaults.Scrim);
    }

    private static void ShowStateColors(ref UiColorSettings colors, in UiColorSettings defaults)
    {
        ShowUiColor("Accent"u8, ref colors.Accent, defaults.Accent);
        ShowUiColor("OnAccent"u8, ref colors.OnAccent, defaults.OnAccent);
        ShowUiColor("ToggleOn"u8, ref colors.ToggleOn, defaults.ToggleOn);
        ShowUiColor("OnToggle"u8, ref colors.OnToggle, defaults.OnToggle);
    }

    private static void ShowAxisColors(ref UiColorSettings colors, in UiColorSettings defaults)
    {
        ShowUiColor("AxisX"u8, ref colors.AxisX, defaults.AxisX);
        ShowUiColor("AxisY"u8, ref colors.AxisY, defaults.AxisY);
        ShowUiColor("AxisZ"u8, ref colors.AxisZ, defaults.AxisZ);
    }

    private static void ShowStatusColors(ref UiColorSettings colors, in UiColorSettings defaults)
    {
        ShowUiColor("Success"u8, ref colors.Success, defaults.Success);
        ShowUiColor("Warning"u8, ref colors.Warning, defaults.Warning);
        ShowUiColor("Error"u8, ref colors.Error, defaults.Error);
        ShowUiColor("OnStatus"u8, ref colors.OnStatus, defaults.OnStatus);
    }

    private static void ShowUiColor(
        ReadOnlySpan<byte> name,
        ref Vector4 color,
        Vector4 defaultColor)
    {
        var options = new EditorUiColorFieldOptions { HasOpacity = defaultColor.W < 1 };
        _ = EditorUi.ColorField(name, ref color, options);
        if (color != defaultColor)
        {
            _ = State.UiChanges.AppendFormat("{0} = "u8, name);
            AppendColor(color, options.HasOpacity);
            _ = State.UiChanges.Append(", was "u8);
            AppendColor(defaultColor, options.HasOpacity);
            _ = State.UiChanges.Append("\n"u8);
        }
    }

    private static void AppendColor(Vector4 color, bool hasOpacity)
    {
        var parts = color * LargestColorPart;
        _ = State.UiChanges.AppendFormat(
            "#{0:x2}{1:x2}{2:x2}"u8,
            (int)MathF.Round(parts.X),
            (int)MathF.Round(parts.Y),
            (int)MathF.Round(parts.Z));
        if (hasOpacity)
        {
            _ = State.UiChanges.AppendFormat("{0:x2}"u8, (int)MathF.Round(parts.W));
        }
    }

    private static void ShowUiSettingsButtons(ref UiSettings settings)
    {
        var options = new EditorUiButtonOptions { IsDisabled = State.UiChanges.IsEmpty };
        if (EditorUi.Button("Copy Changes"u8, options))
        {
            Display.Copy(State.UiChanges.AsUtf8());
        }

        EditorUi.SameLine();
        if (EditorUi.Button("Reset"u8, options))
        {
            settings = UiSettings.CreateDefault();
        }
    }
}
