// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class UiShadow
{
    public const float OffsetY = 8;
    public const float Blur = 24;
    public const float Deviation = Blur / 2;
    public const float Reach = Deviation * 3;

    public static readonly ColorSrgb Color = ColorSrgb.FromHex("#000000"u8).WithOpacity(0.5f);
}
