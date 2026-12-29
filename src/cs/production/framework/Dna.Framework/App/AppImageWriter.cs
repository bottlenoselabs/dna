// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AppImageWriter
{
    private MemoryBudget _budget;
    private MemoryAllocator _allocator;
    private MemoryBlock _block;

    public readonly bool IsAlive => !_block.IsEmpty;

    public static Result Create(GpuTexture image, out AppImageWriter writer)
    {
        writer = default;
        var format = image.Format;
        if (format is not (GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Unorm or GpuFormat.Rgba8Srgb))
        {
            return Error.Create(ErrorCode.NotSupported, "Images can only be written of 8-bit colors, and the game's images are {0}."u8, (int)format);
        }

        writer._budget = MemoryBudget.Create("Images"u8, long.MaxValue, isMeasured: false);
        writer._allocator = Memory.CreateAllocator(writer._budget, "Images"u8);
        var allocated = writer.Allocate(image);
        if (allocated.IsError)
        {
            writer.Destroy();
            return allocated.Error;
        }

        return Result.Success;
    }

    public Result Resize(GpuTexture image)
    {
        var lastBlock = _block;
        var allocated = Allocate(image);
        if (allocated.IsError)
        {
            return allocated.Error;
        }

        _allocator.Free(lastBlock);
        return Result.Success;
    }

    public readonly ReadOnlySpan<byte> WritePng(GpuTexture image)
    {
        var pixelsLength = GetPixelsLength(image.Width, image.Height);
        var pixels = _block.Bytes[..pixelsLength];
        var pngBytes = _block.Bytes[pixelsLength..];
        image.ReadPixels(pixels);
        var pngLength = Png.Write(
            pixels,
            image.Width,
            image.Height,
            image.Format == GpuFormat.Bgra8Srgb,
            pngBytes);
        return pngBytes[..pngLength];
    }

    public void Destroy()
    {
        if (_allocator.IsAlive)
        {
            _allocator.Free(_block);
            _allocator.Destroy();
        }

        if (_budget.IsAlive)
        {
            _budget.Destroy();
        }

        this = default;
    }

    private Result Allocate(GpuTexture image)
    {
        var width = image.Width;
        var height = image.Height;
        if (width > Png.MaximumSide || height > Png.MaximumSide)
        {
            return Error.Create(ErrorCode.OutOfRange, "Images can be at most {0} pixels on a side, and the game's are {1} by {2}."u8, Png.MaximumSide, width, height);
        }

        var block = _allocator.Allocate(GetPixelsLength(width, height) + (int)Png.GetLength(width, height));
        if (block.IsEmpty)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's images."u8);
        }

        _block = block;
        return Result.Success;
    }

    private static int GetPixelsLength(int width, int height)
    {
        return width * height * GpuTexture.BytesPerPixel;
    }
}
