// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct UiCorners
{
    public float TopLeft { get; init; }

    public float TopRight { get; init; }

    public float BottomRight { get; init; }

    public float BottomLeft { get; init; }

    public static UiCorners CreateRound(float radius)
    {
        return new UiCorners
        {
            TopLeft = radius,
            TopRight = radius,
            BottomRight = radius,
            BottomLeft = radius
        };
    }

    public static UiCorners CreateRoundTop(float radius)
    {
        return new UiCorners
        {
            TopLeft = radius,
            TopRight = radius
        };
    }

    public static UiCorners CreateRoundBottom(float radius)
    {
        return new UiCorners
        {
            BottomRight = radius,
            BottomLeft = radius
        };
    }
}
