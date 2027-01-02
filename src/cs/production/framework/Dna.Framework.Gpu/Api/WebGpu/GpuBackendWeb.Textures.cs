// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendWeb
{
    private const int MaximumTextureCount = 15;
    private const int MaximumSamplerCount = 4;

    private static int _textureCount;
    private static int _samplerCount;

    public static Result CreateSharedTexture(
        in GpuTextureOptions options,
        nint surface,
        int plane,
        ref GpuTextureState state)
    {
        return new Error(ErrorCode.NotSupported, "Textures can only be shared between programs with Metal."u8);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        if (options.IsWrittenByShaders)
        {
            return new Error(ErrorCode.NotSupported, "With WebGPU, DNA can only copy and draw to textures yet, not compute to them."u8);
        }

        if (isRenderTarget && options.Format is not (GpuPixelFormat.Bgra8Srgb or GpuPixelFormat.Rgba16Float or GpuPixelFormat.Depth32Float))
        {
            return new Error(ErrorCode.NotSupported, "With WebGPU, a texture to draw to can only be Bgra8Srgb, Rgba16Float or Depth32Float yet."u8);
        }

        if (options.IsMultisampled || options.Format == GpuPixelFormat.Depth32Float)
        {
            return CreateAttachment(options, ref state);
        }

        if (_textureCount == MaximumTextureCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "With WebGPU, there can be {0} textures at most."u8, MaximumTextureCount);
        }

        var texture = WebGpu.CreateTexture(
            options.Width,
            options.Height,
            (int)options.Format,
            isRenderTarget ? 1 : 0);
        if (texture == 0)
        {
            return CreateTooLargeError(options);
        }

        _textureCount++;
        state.GpuId = (ulong)texture;
        state.MipmapCount = 1;
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        if (state.Attachment != 0)
        {
            WebGpu.DestroyAttachment(state.Attachment);
            return;
        }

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
        state.GpuId = (ulong)WebGpu.CreateSampler((int)options.Filter, (int)options.Wrap);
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

    private static Result CreateAttachment(in GpuTextureOptions options, ref GpuTextureState state)
    {
        state.Attachment = WebGpu.CreateAttachment(
            options.Width,
            options.Height,
            (int)options.Format,
            options.IsMultisampled ? 1 : 0);
        state.GpuId = options.IsMultisampled ? 0 : (ulong)state.Attachment;
        state.MipmapCount = 1;
        return state.Attachment == 0 ? CreateTooLargeError(options) : Result.Success;
    }

    private static Error CreateTooLargeError(in GpuTextureOptions options)
    {
        return Error.Create(ErrorCode.OutOfRange, "WebGPU can't have a texture of {0} by {1} pixels on this computer."u8, options.Width, options.Height);
    }
}
