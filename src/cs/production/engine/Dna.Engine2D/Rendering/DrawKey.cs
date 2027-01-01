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
    private const int BlendBitCount = 2;
    private const int DepthShift = EntityBitCount + 1;
    private const ulong Added = 1UL << EntityBitCount;
    private const ulong Blended = 1UL << (DepthBitCount + DepthShift);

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
            return (depthFromNear << DepthShift) | entityFromLast;
        }

        var added = blend == GpuBlend.Add ? Added : 0;
        return Blended | (depthFromFar << DepthShift) | added | entity;
    }

    public static bool IsAdded(ulong key)
    {
        return (key & Added) != 0;
    }

    public static ulong GetOrderFromFar(
        GpuBlend blend,
        int depth,
        int entitySlot)
    {
        var depthFromFar = (ulong)GetDepthFromFar(depth);
        var blendFromFar = blend switch
        {
            GpuBlend.None => 0UL,
            GpuBlend.Alpha => 1UL,
            _ => 2UL
        };
        return (((depthFromFar << BlendBitCount) | blendFromFar) << EntityBitCount) | (uint)entitySlot;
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
