// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class UiTextStyles
{
    internal const int Count = 13;
    internal const int FaceCount = 3;
    public const float LabelHeight = 12;
    public const float LabelLineHeight = 16;

    internal static UiFontFace GetFace(UiTextStyle style)
    {
        return style switch
        {
            UiTextStyle.Value or UiTextStyle.GameValue => UiFontFace.Mono,
            UiTextStyle.LabelStrong or UiTextStyle.Heading or UiTextStyle.Display => UiFontFace.SansSemiBold,
            UiTextStyle.PanelTitle or UiTextStyle.BlockLabel => UiFontFace.SansSemiBold,
            UiTextStyle.GameDisplay or UiTextStyle.GameTitle or UiTextStyle.GameLabel => UiFontFace.SansSemiBold,
            _ => UiFontFace.Sans
        };
    }

    public static float GetHeight(UiTextStyle style)
    {
        return style switch
        {
            UiTextStyle.Body => 13,
            UiTextStyle.Heading => 16,
            UiTextStyle.Display => 28,
            UiTextStyle.PanelTitle => 11,
            UiTextStyle.BlockLabel => 10,
            UiTextStyle.GameDisplay => 64,
            UiTextStyle.GameTitle => 40,
            UiTextStyle.GameBody or UiTextStyle.GameValue => 24,
            UiTextStyle.GameLabel => 20,
            _ => LabelHeight
        };
    }

    public static float GetLineHeight(UiTextStyle style)
    {
        return style switch
        {
            UiTextStyle.Body => 20,
            UiTextStyle.Heading => 24,
            UiTextStyle.Display => 32,
            UiTextStyle.BlockLabel => 12,
            UiTextStyle.GameDisplay => 72,
            UiTextStyle.GameTitle => 48,
            UiTextStyle.GameBody or UiTextStyle.GameValue => 32,
            UiTextStyle.GameLabel => 24,
            _ => LabelLineHeight
        };
    }

    internal static float GetLetterSpacing(UiTextStyle style)
    {
        return style switch
        {
            UiTextStyle.PanelTitle => 0.06f,
            UiTextStyle.GameDisplay => -0.02f,
            UiTextStyle.GameLabel => 0.04f,
            _ => 0
        };
    }

    internal static StringSpan GetPath(UiFontFace face)
    {
        return face switch
        {
            UiFontFace.Mono => "Dna/Ui/IBMPlexMono-Regular.font"u8,
            UiFontFace.SansSemiBold => "Dna/Ui/IBMPlexSans-SemiBold.font"u8,
            _ => "Dna/Ui/IBMPlexSans-Regular.font"u8
        };
    }
}
