// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Tiles
{
    public const int Size = 16;
    public const int Wall = 1;
    public const int Backdrop = 2;
    public const int SteepRisingRight = 3;
    public const int SteepRisingLeft = 4;
    public const int GentleRisingRightLow = 5;
    public const int GentleRisingRightHigh = 6;
    public const int GentleRisingLeftHigh = 7;
    public const int GentleRisingLeftLow = 8;
    public const int Pillar = 9;
    public const int Count = 9;

    public static Vector2 GetSlopeHeights(int tile)
    {
        return tile switch
        {
            SteepRisingRight => new Vector2(0, Size),
            SteepRisingLeft => new Vector2(Size, 0),
            GentleRisingRightLow => new Vector2(0, Size / 2),
            GentleRisingRightHigh => new Vector2(Size / 2, Size),
            GentleRisingLeftHigh => new Vector2(Size, Size / 2),
            GentleRisingLeftLow => new Vector2(Size / 2, 0),
            _ => new Vector2(Size)
        };
    }
}
