// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[PublicAPI]
public struct UiColorSettings
{
    public Color BackgroundViewport;
    public Color BackgroundPanel;
    public Color BackgroundRaised;
    public Color Divider;
    public Color BorderStrong;
    public Color Text;
    public Color TextMuted;
    public Color Accent;
    public Color OnAccent;
    public Color ToggleOn;
    public Color OnToggle;
    public Color AxisX;
    public Color AxisY;
    public Color AxisZ;
    public Color Success;
    public Color OnStatus;
    public Color Warning;
    public Color Error;
    public Color Scrim;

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
