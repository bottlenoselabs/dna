// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class UiColors
{
    public static readonly ColorSrgb BackgroundViewport = ColorSrgb.FromHex("#141518"u8);
    public static readonly ColorSrgb BackgroundPanel = ColorSrgb.FromHex("#1e2024"u8);
    public static readonly ColorSrgb BackgroundRaised = ColorSrgb.FromHex("#2a2d33"u8);
    public static readonly ColorSrgb Divider = ColorSrgb.FromHex("#3a3e46"u8);
    public static readonly ColorSrgb BorderStrong = ColorSrgb.FromHex("#6b7280"u8);
    public static readonly ColorSrgb Text = ColorSrgb.FromHex("#e6e8eb"u8);
    public static readonly ColorSrgb TextMuted = ColorSrgb.FromHex("#9aa1ac"u8);
    public static readonly ColorSrgb Accent = ColorSrgb.FromHex("#4c9dff"u8);
    public static readonly ColorSrgb OnAccent = ColorSrgb.FromHex("#141518"u8);
    public static readonly ColorSrgb ToggleOn = ColorSrgb.FromHex("#c5cad3"u8);
    public static readonly ColorSrgb OnToggle = ColorSrgb.FromHex("#141518"u8);
    public static readonly ColorSrgb AxisX = ColorSrgb.FromHex("#ff5c6c"u8);
    public static readonly ColorSrgb AxisY = ColorSrgb.FromHex("#9bdb4d"u8);
    public static readonly ColorSrgb AxisZ = ColorSrgb.FromHex("#3d8bff"u8);
    public static readonly ColorSrgb Success = ColorSrgb.FromHex("#35c9b0"u8);
    public static readonly ColorSrgb OnStatus = ColorSrgb.FromHex("#141518"u8);
    public static readonly ColorSrgb Warning = ColorSrgb.FromHex("#f5c04a"u8);
    public static readonly ColorSrgb Error = ColorSrgb.FromHex("#f4706a"u8);
    public static readonly ColorSrgb Scrim = ColorSrgb.FromHex("#0a0b0d"u8).WithOpacity(0.6f);
}
