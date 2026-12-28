// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GameImages
{
    private MemoryBudget _budget;
    private MemoryAllocator _allocator;
    private MemoryBlock _block;
    private long _interval;
    private int _folderLength;
    private int _width;
    private int _height;
    private bool _isBgra;

    public readonly bool IsAlive => !_block.IsEmpty;

    private readonly Span<byte> Folder => _block.Bytes[.._folderLength];

    private readonly Span<byte> Pixels => _block.Bytes.Slice(_folderLength, GetPixelsLength(_width, _height));

    private readonly Span<byte> PngBytes => _block.Bytes[(_folderLength + GetPixelsLength(_width, _height))..];

    public static bool IsPossible(bool hasWindow)
    {
        return !hasWindow && GpuDevice.Api != GpuApi.None;
    }

    public static Result Create(
        ReadOnlySpan<byte> folder,
        long interval,
        GpuTexture renderTarget,
        out GameImages images)
    {
        images = default;
        var format = renderTarget.Format;
        if (format is not (GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Unorm or GpuFormat.Rgba8Srgb))
        {
            return Error.Create(ErrorCode.NotSupported, "Images can only be written of 8-bit colors, and the game's images are {0}."u8, (int)format);
        }

        var folderCreated = Files.CreateFolder(FileFolder.System, folder);
        if (folderCreated.IsError)
        {
            return folderCreated.Error;
        }

        images._budget = MemoryBudget.Create("Images"u8, long.MaxValue, isMeasured: false);
        images._allocator = Memory.CreateAllocator(images._budget, "Images"u8);
        images._interval = Math.Max(interval, 1);
        images._isBgra = format == GpuFormat.Bgra8Srgb;
        var allocated = images.Allocate(folder, renderTarget);
        if (allocated.IsError)
        {
            images.Destroy();
            return allocated.Error;
        }

        return Result.Success;
    }

    public Result Resize(GpuTexture renderTarget)
    {
        var lastBlock = _block;
        var allocated = Allocate(Folder, renderTarget);
        if (allocated.IsError)
        {
            return allocated.Error;
        }

        _allocator.Free(lastBlock);
        return Result.Success;
    }

    public readonly bool IsDue(long frame)
    {
        return IsAlive && frame % _interval == 0;
    }

    public readonly Result Write(long frame, GpuTexture renderTarget)
    {
        renderTarget.ReadPixels(Pixels);
        var pngLength = Png.Write(Pixels, _width, _height, _isBgra, PngBytes);

        Span<byte> path = stackalloc byte[Files.MaximumPathLength + 1];
        var folder = Folder;
        var isFolderEnded = folder[^1] is (byte)'/' or (byte)'\\';
        var template = isFolderEnded ? "{0}{1:D6}.png"u8 : "{0}/{1:D6}.png"u8;
        var pathLength = Strings.Format(path, template, 2, folder, frame, default, default, out var isWhole);
        if (!isWhole || pathLength > Files.MaximumPathLength)
        {
            return Error.Create(ErrorCode.OutOfRange, "The path of frame {0}'s image is longer than {1} bytes."u8, frame, Files.MaximumPathLength);
        }

        var created = Files.CreateWithoutLog(FileFolder.System, path[..pathLength]);
        if (created.IsError)
        {
            return created.Error;
        }

        var writer = created.Value;
        var written = writer.Write(PngBytes[..pngLength]);
        writer.Close();
        return written.IsError ? written.Error : Result.Success;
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

    private Result Allocate(ReadOnlySpan<byte> folder, GpuTexture renderTarget)
    {
        var width = renderTarget.Width;
        var height = renderTarget.Height;
        if (width > Png.MaximumSide || height > Png.MaximumSide)
        {
            return Error.Create(ErrorCode.OutOfRange, "Images can be at most {0} pixels on a side, and the game's are {1} by {2}."u8, Png.MaximumSide, width, height);
        }

        var block = _allocator.Allocate(folder.Length + GetPixelsLength(width, height) + (int)Png.GetLength(width, height));
        if (block.IsEmpty)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's images."u8);
        }

        folder.CopyTo(block.Bytes);
        _block = block;
        _folderLength = folder.Length;
        _width = width;
        _height = height;
        return Result.Success;
    }

    private static int GetPixelsLength(int width, int height)
    {
        return width * height * GpuTexture.BytesPerPixel;
    }
}
