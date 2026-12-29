// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuTexturePixels
{
    public static Result Copy(ReadOnlySpan<byte> pixels, GpuTexture texture)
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
            if (texture.MipmapCount > 1)
            {
                commands.GenerateMipmaps(texture);
            }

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
