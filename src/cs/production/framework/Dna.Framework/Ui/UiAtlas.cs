// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class UiAtlas
{
    public const int LargestSide = 4096;

    public static Result<GpuTexture> CreateTexture(
        ReadOnlySpan<byte> pixels,
        int width,
        int height)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = GpuFormat.Rgba8Unorm
        };
        var texture = GpuDevice.CreateTexture(textureOptions);
        if (texture.IsError)
        {
            return texture.Error;
        }

        var copied = CopyToTexture(pixels, texture.Value);
        if (copied.IsError)
        {
            texture.Value.Destroy();
            return copied.Error;
        }

        return texture.Value;
    }

    private static Result CopyToTexture(ReadOnlySpan<byte> pixels, GpuTexture texture)
    {
        var createdHeap = GpuDevice.CreateHeap(pixels.Length);
        var createdCommandPool = GpuDevice.CreateCommandPool();
        var createdCompletion = GpuDevice.CreateTimeline();
        var isCreated = createdHeap.TryGetValue(out var heap) & createdCommandPool.TryGetValue(out var commandPool) & createdCompletion.TryGetValue(out var completion);
        if (isCreated)
        {
            pixels.CopyTo(heap.GetSpan<byte>(0, pixels.Length));
            var commands = commandPool.Begin();
            commands.CopyToTexture(heap, 0, texture);
            commands.End();
            GpuDevice.Submit(commands, completion, 1);
            completion.Wait(1);
        }

        completion.Destroy();
        commandPool.Destroy();
        heap.Destroy();
        if (createdHeap.IsError)
        {
            return createdHeap.Error;
        }

        return createdCommandPool.IsError ? createdCommandPool.Error : createdCompletion.ToResult();
    }
}
