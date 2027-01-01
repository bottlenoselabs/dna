// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct FrameImages
{
    private MemoryBudget _budget;
    private MemoryAllocator _allocator;
    private StringBounded _folder;
    private long _interval;

    public readonly bool IsAlive => _folder.IsAlive;

    public static bool IsPossible(bool hasWindow)
    {
        return !hasWindow && Gpu.Api != GpuApi.None;
    }

    public static Result Create(
        StringSpan folder,
        long interval,
        GpuTexture renderTarget,
        out FrameImages images)
    {
        images = default;
        var format = renderTarget.Format;
        if (format is not (GpuPixelFormat.Bgra8Srgb or GpuPixelFormat.Rgba8Unorm or GpuPixelFormat.Rgba8Srgb))
        {
            return Error.Create(ErrorCode.NotSupported, "Images can only be written of 8-bit colors, and the game's images are {0}."u8, (int)format);
        }

        var folderCreated = File.CreateFolder(FileFolder.System, folder);
        if (folderCreated.IsError)
        {
            return folderCreated.Error;
        }

        images._budget = MemoryBudget.Create("Images"u8, long.MaxValue, isMeasured: false);
        images._allocator = Memory.CreateAllocator(images._budget, "Images"u8);
        images._folder = StringBounded.Create(images._allocator, folder.Length);
        _ = images._folder.Append(folder);
        images._interval = Math.Max(interval, 1);
        return Result.Success;
    }

    public readonly bool IsDue(long frame)
    {
        return IsAlive && frame % _interval == 0;
    }

    public readonly Result Write(long frame, GpuTexture renderTarget)
    {
        Span<byte> path = stackalloc byte[File.MaximumPathLength + 1];
        var isFolderEnded = _folder.AsUtf8()[^1] is (byte)'/' or (byte)'\\';
        var template = isFolderEnded ? "{0}{1:D6}.png"u8 : "{0}/{1:D6}.png"u8;
        var pathLength = Strings.Format(path, template, 2, _folder, frame, default, default, out var isWhole);
        if (!isWhole || pathLength > File.MaximumPathLength)
        {
            return Error.Create(ErrorCode.OutOfRange, "The path of frame {0}'s image is longer than {1} bytes."u8, frame, File.MaximumPathLength);
        }

        var created = File.CreateWithoutLog(FileFolder.System, path[..pathLength]);
        if (created.IsError)
        {
            return created.Error;
        }

        var width = renderTarget.Width;
        var height = renderTarget.Height;
        var pixels = ArrayFrozen.Create<byte>(_allocator, width * height * GpuTexture.BytesPerPixel);
        var png = ArrayFrozen.Create<byte>(_allocator, (int)Png.GetMostBytes(width, height));
        renderTarget.ReadPixels(pixels.AsSpan());
        var pngLength = Png.Write(
            pixels.AsSpan(),
            width,
            height,
            renderTarget.Format == GpuPixelFormat.Bgra8Srgb,
            png.AsSpan());
        var writer = created.Value;
        var written = writer.Write(png.AsSpan()[..pngLength]);
        writer.Close();
        png.Destroy();
        pixels.Destroy();
        return written.IsError ? written.Error : Result.Success;
    }

    public void Destroy()
    {
        _folder.Destroy();
        _allocator.Destroy();
        if (_budget.IsAlive)
        {
            _budget.Destroy();
        }

        this = default;
    }
}
