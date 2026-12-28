// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[NotState]
internal struct SpriteImages
{
    public int Count;
    public SpriteImageGpuIds GpuIds;

    public readonly ulong GetGpuId(int number)
    {
        return number >= 1 && number <= Count ? GpuIds[number - 1] : 0;
    }
}
