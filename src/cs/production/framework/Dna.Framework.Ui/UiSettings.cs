// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[PublicAPI]
public struct UiSettings
{
    public float Space1;
    public float Space2;
    public float Space3;
    public float Space4;
    public float LabelGap;
    public float RowHeight;
    public float HeaderHeight;
    public float BorderWidth;
    public float FocusWidth;
    public float RadiusSmall;
    public float RadiusMedium;
    public float RadiusLarge;
    public float Icon;
    public float Chevron;
    public UiColorSettings Colors;

    public static UiSettings CreateDefault()
    {
        return new UiSettings
        {
            Space1 = UiSizes.Space1,
            Space2 = UiSizes.Space2,
            Space3 = UiSizes.Space3,
            Space4 = UiSizes.Space4,
            LabelGap = UiSizes.LabelGap,
            RowHeight = UiSizes.RowHeight,
            HeaderHeight = UiSizes.HeaderHeight,
            BorderWidth = UiSizes.BorderWidth,
            FocusWidth = UiSizes.FocusWidth,
            RadiusSmall = UiSizes.RadiusSmall,
            RadiusMedium = UiSizes.RadiusMedium,
            RadiusLarge = UiSizes.RadiusLarge,
            Icon = UiSizes.Icon,
            Chevron = UiSizes.Chevron,
            Colors = UiColorSettings.CreateDefault()
        };
    }
}
