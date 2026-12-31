// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[PublicAPI]
public struct UiColorSettings
{
    public Vector4 BackgroundViewport;
    public Vector4 BackgroundPanel;
    public Vector4 BackgroundRaised;
    public Vector4 Divider;
    public Vector4 BorderStrong;
    public Vector4 Text;
    public Vector4 TextMuted;
    public Vector4 Accent;
    public Vector4 OnAccent;
    public Vector4 ToggleOn;
    public Vector4 OnToggle;
    public Vector4 AxisX;
    public Vector4 AxisY;
    public Vector4 AxisZ;
    public Vector4 Success;
    public Vector4 OnStatus;
    public Vector4 Warning;
    public Vector4 Error;
    public Vector4 Scrim;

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
