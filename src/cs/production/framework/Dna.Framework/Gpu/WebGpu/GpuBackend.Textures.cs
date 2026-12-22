// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackend
{
    private const int MaximumTextureCount = 16;
    private const int MaximumSamplerCount = 4;

    private static int _textureCount;
    private static int _samplerCount;

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        if (isRenderTarget || options.IsWrittenByShaders)
        {
            return new Error(ErrorCode.NotSupported, "With WebGPU, DNA can only copy to textures yet, not draw or compute to them."u8);
        }

        if (_textureCount == MaximumTextureCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "With WebGPU, there can be {0} textures at most."u8, MaximumTextureCount);
        }

        var texture = WebGpu.CreateTexture(options.Width, options.Height, options.Format);
        if (texture == 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "WebGPU can't have a texture of {0} by {1} pixels on this computer."u8, options.Width, options.Height);
        }

        _textureCount++;
        state.GpuId = (ulong)texture;
        state.MipmapCount = 1;
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        WebGpu.DestroyTexture((int)state.GpuId);
        _textureCount--;
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        state = default;
        if (options.DepthCompare != GpuCompare.None)
        {
            return new Error(ErrorCode.NotSupported, "DNA has no samplers that compare depths with WebGPU yet."u8);
        }

        if (_samplerCount == MaximumSamplerCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "With WebGPU, there can be {0} samplers at most."u8, MaximumSamplerCount);
        }

        _samplerCount++;
        state.GpuId = (ulong)WebGpu.CreateSampler(options.Filter, options.Wrap);
        return Result.Success;
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        WebGpu.DestroySampler((int)state.GpuId);
        _samplerCount--;
    }

    public static void CopyToTexture(
        in GpuCommandPoolState state,
        in GpuHeapState heap,
        long offset,
        in GpuTextureState texture)
    {
        WebGpu.CopyToTexture(state.Commands, (uint)(heap.GpuAddress + (ulong)offset), (int)texture.GpuId);
    }
}
