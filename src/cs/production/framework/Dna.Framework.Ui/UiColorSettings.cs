// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[PublicAPI]
public struct UiColorSettings
{
    public ColorSrgb BackgroundViewport;
    public ColorSrgb BackgroundPanel;
    public ColorSrgb BackgroundRaised;
    public ColorSrgb Divider;
    public ColorSrgb BorderStrong;
    public ColorSrgb Text;
    public ColorSrgb TextMuted;
    public ColorSrgb Accent;
    public ColorSrgb OnAccent;
    public ColorSrgb ToggleOn;
    public ColorSrgb OnToggle;
    public ColorSrgb AxisX;
    public ColorSrgb AxisY;
    public ColorSrgb AxisZ;
    public ColorSrgb Success;
    public ColorSrgb OnStatus;
    public ColorSrgb Warning;
    public ColorSrgb Error;
    public ColorSrgb Scrim;

    public static UiColorSettings CreateDefault()
    {
        return new UiColorSettings
        {
            BackgroundViewport = UiColors.BackgroundViewport,
            BackgroundPanel = UiColors.BackgroundPanel,
            BackgroundRaised = UiColors.BackgroundRaised,
            Divider = UiColors.Divider,
            BorderStrong = UiColors.BorderStrong,
            Text = UiColors.Text,
            TextMuted = UiColors.TextMuted,
            Accent = UiColors.Accent,
            OnAccent = UiColors.OnAccent,
            ToggleOn = UiColors.ToggleOn,
            OnToggle = UiColors.OnToggle,
            AxisX = UiColors.AxisX,
            AxisY = UiColors.AxisY,
            AxisZ = UiColors.AxisZ,
            Success = UiColors.Success,
            OnStatus = UiColors.OnStatus,
            Warning = UiColors.Warning,
            Error = UiColors.Error,
            Scrim = UiColors.Scrim
        };
    }
}
