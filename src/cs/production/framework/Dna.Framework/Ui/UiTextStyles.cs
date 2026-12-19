// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class UiTextStyles
{
    public const int Count = 6;
    public const int FaceCount = 3;
    public const float LabelHeight = 12;
    public const float LabelLineHeight = 16;

    public static UiFontFace GetFace(UiTextStyle style)
    {
        return style switch
        {
            UiTextStyle.Value => UiFontFace.Mono,
            UiTextStyle.Heading or UiTextStyle.Display or UiTextStyle.PanelTitle => UiFontFace.SansSemiBold,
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
            _ => LabelLineHeight
        };
    }

    public static float GetLetterSpacing(UiTextStyle style)
    {
        return style == UiTextStyle.PanelTitle ? 0.06f : 0;
    }

    public static ReadOnlySpan<byte> GetPath(UiFontFace face)
    {
        return face switch
        {
            UiFontFace.Mono => "Dna/Ui/IBMPlexMono-Regular.font"u8,
            UiFontFace.SansSemiBold => "Dna/Ui/IBMPlexSans-SemiBold.font"u8,
            _ => "Dna/Ui/IBMPlexSans-Regular.font"u8
        };
    }
}
