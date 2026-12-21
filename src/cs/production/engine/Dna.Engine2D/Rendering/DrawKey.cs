// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class DrawKey
{
    public const int MinimumDepth = -8_388_608;
    public const int MaximumDepth = 8_388_607;

    private const int DepthCount = 16_777_216;
    private const int DepthBitCount = 24;
    private const int EntityBitCount = 32;
    private const ulong Blended = 1UL << (DepthBitCount + EntityBitCount);

    public static ulong Create(
        GpuBlend blend,
        int depth,
        int entitySlot)
    {
        var depthFromFar = (ulong)GetDepthFromFar(depth);
        var entity = (ulong)(uint)entitySlot;
        if (blend == GpuBlend.None)
        {
            var depthFromNear = (ulong)(DepthCount - 1) - depthFromFar;
            var entityFromLast = uint.MaxValue - entity;
            return (depthFromNear << EntityBitCount) | entityFromLast;
        }

        return Blended | (depthFromFar << EntityBitCount) | entity;
    }

    public static float GetGpuDepth(int depth)
    {
        return (GetDepthFromFar(depth) + 1) / (float)DepthCount;
    }

    private static int GetDepthFromFar(int depth)
    {
        return Math.Clamp(depth, MinimumDepth, MaximumDepth) - MinimumDepth;
    }
}
