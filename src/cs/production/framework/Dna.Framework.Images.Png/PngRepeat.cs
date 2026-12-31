// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct PngRepeat
{
    public readonly int PixelCount;
    public readonly int Distance;

    public PngRepeat(int pixelCount, int distance)
    {
        PixelCount = pixelCount;
        Distance = distance;
    }
}
