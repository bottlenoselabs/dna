// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public readonly struct WorldFrameDrawer
{
    private const int VerticesPerSprite = 6;
    private const int VerticesPerTile = 6;

    internal GpuRenderPipeline CutOutPipeline { get; init; }

    internal GpuRenderPipeline BlendedPipeline { get; init; }

    internal GpuRenderPipeline AddedPipeline { get; init; }

    internal GpuRenderPipeline TileMapPipeline { get; init; }

    internal ulong SamplerId { get; init; }

    internal Vector2 CameraPosition { get; init; }

    internal Vector2 WorldToScreen { get; init; }

    internal GpuSpan<SpriteInstance> Sprites { get; init; }

    internal ArrayFrozen<ulong> Keys { get; init; }

    internal ArrayFrozen<uint> Order { get; init; }

    internal ArrayFrozen<float> GlowShares { get; init; }

    internal int SpriteCount { get; init; }

    internal int CutOutCount { get; init; }

    internal int GlowingCount { get; init; }

    internal ArrayBounded<TileMapDraw> TileMaps { get; init; }

    public void Draw(GpuCommands commands)
    {
        var order = SortSprites(commands.MemoryGpu);
        if (order.IsAlive)
        {
            DrawSprites(commands, CutOutPipeline, order.GetGpuSpan(0, CutOutCount));
        }

        DrawTileMaps(commands);
        if (order.IsAlive)
        {
            DrawBlendedSprites(commands, order);
        }
    }

    internal void DrawGlowing(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        ulong worldDepth)
    {
        var glowingOrder = commands.MemoryGpu.CreateArray<uint>(GlowingCount);
        if (!glowingOrder.IsAlive)
        {
            return;
        }

        var glowingCount = WriteGlowingOrder(glowingOrder.AsSpan());
        DrawSprites(
            commands,
            pipeline,
            glowingOrder.GetGpuSpan(0, glowingCount),
            worldDepth);
    }

    private GpuArray<uint> SortSprites(MemoryAllocatorLinearGpu memory)
    {
        if (SpriteCount == 0)
        {
            return default;
        }

        var sorted = memory.CreateArray<uint>(SpriteCount);
        if (!sorted.IsAlive)
        {
            GlowShares.AsSpan().Clear();
            return default;
        }

        var order = Order.AsSpan()[..SpriteCount];
        var keysScratch = Memory.LocalStack.CreateArrayFrozen<ulong>(SpriteCount);
        var orderScratch = Memory.LocalStack.CreateArrayFrozen<uint>(SpriteCount);
        Sorting.SortByKey(
            Keys.AsSpan()[..SpriteCount],
            order,
            keysScratch.AsSpan(),
            orderScratch.AsSpan());
        orderScratch.Destroy();
        keysScratch.Destroy();
        order.CopyTo(sorted.AsSpan());
        return sorted;
    }

    private int WriteGlowingOrder(Span<uint> glowingOrder)
    {
        ReadOnlySpan<float> glowShares = GlowShares.AsSpan();
        var glowingCount = 0;
        foreach (var sprite in Order.AsSpan()[..SpriteCount])
        {
            if (glowShares[(int)sprite] > 0)
            {
                glowingOrder[glowingCount] = sprite;
                glowingCount++;
            }
        }

        return glowingCount;
    }

    private void DrawBlendedSprites(GpuCommands commands, GpuArray<uint> order)
    {
        ReadOnlySpan<ulong> keys = Keys.AsSpan()[..SpriteCount];
        var start = CutOutCount;
        while (start < SpriteCount)
        {
            var isAdded = DrawKey.IsAdded(keys[start]);
            var end = start + 1;
            while (end < SpriteCount && DrawKey.IsAdded(keys[end]) == isAdded)
            {
                end++;
            }

            DrawSprites(commands, isAdded ? AddedPipeline : BlendedPipeline, order.GetGpuSpan(start, end - start));
            start = end;
        }
    }

    private void DrawSprites(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        GpuSpan<uint> order,
        ulong worldDepth = 0)
    {
        if (order.Count == 0)
        {
            return;
        }

        var values = new SpriteArguments
        {
            Sprites = Sprites,
            Order = order,
            CameraPosition = CameraPosition,
            WorldToScreen = WorldToScreen,
            Sampler = SamplerId,
            WorldDepth = worldDepth
        };
        var arguments = commands.MemoryGpu.CreateArguments(values);
        if (arguments.IsAlive)
        {
            commands.BindPipeline(pipeline);
            commands.Draw(arguments.GpuAddress, VerticesPerSprite, order.Count);
        }
    }

    private void DrawTileMaps(GpuCommands commands)
    {
        if (!TileMaps.IsAlive || TileMaps.Count == 0)
        {
            return;
        }

        commands.BindPipeline(TileMapPipeline);
        foreach (ref readonly var tileMap in TileMaps.AsSpan())
        {
            commands.Draw(tileMap.Arguments, VerticesPerTile, tileMap.TileCount);
        }
    }
}
