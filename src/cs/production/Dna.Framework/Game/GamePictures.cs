// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GamePictures
{
    private MemoryBlock _folder;
    private MemoryBlock _pixels;
    private MemoryBlock _png;
    private long _interval;
    private int _width;
    private int _height;
    private bool _isBgra;

    public readonly bool IsAlive => !_png.IsEmpty;

    public static bool IsPossible(bool hasWindow)
    {
        return !hasWindow && GpuDevice.Api != GpuApi.None;
    }

    public static Result Create(
        ReadOnlySpan<byte> folder,
        long interval,
        GpuTexture renderTarget,
        out GamePictures pictures)
    {
        pictures = default;
        var format = renderTarget.Format;
        if (format is not (GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Unorm or GpuFormat.Rgba8Srgb))
        {
            return Error.Create(ErrorCode.NotSupported, "Pictures can only be written of 8-bit colors, and the game's pictures are {0}."u8, (int)format);
        }

        var width = renderTarget.Width;
        var height = renderTarget.Height;
        if (width > Png.MaximumSide || height > Png.MaximumSide)
        {
            return Error.Create(ErrorCode.OutOfRange, "Pictures can be at most {0} pixels on a side, and the game's are {1} by {2}."u8, Png.MaximumSide, width, height);
        }

        var folderCreated = Files.CreateFolder(FileFolder.System, folder);
        if (folderCreated.IsError)
        {
            return folderCreated.Error;
        }

        pictures._folder = Memory.Allocator.Allocate(folder.Length);
        pictures._pixels = Memory.Allocator.Allocate(width * height * GpuTexture.BytesPerPixel);
        pictures._png = Memory.Allocator.Allocate((int)Png.GetLength(width, height));
        if (pictures._folder.IsEmpty || pictures._pixels.IsEmpty || pictures._png.IsEmpty)
        {
            pictures.Destroy();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's pictures."u8);
        }

        folder.CopyTo(pictures._folder.Bytes);
        pictures._interval = Math.Max(interval, 1);
        pictures._width = width;
        pictures._height = height;
        pictures._isBgra = format == GpuFormat.Bgra8Srgb;
        return Result.Success;
    }

    public readonly bool IsDue(long frame)
    {
        return IsAlive && frame % _interval == 0;
    }

    public readonly Result Write(long frame, GpuTexture renderTarget)
    {
        renderTarget.ReadPixels(_pixels.Bytes);
        var pngLength = Png.Write(_pixels.Bytes, _width, _height, _isBgra, _png.Bytes);

        Span<byte> path = stackalloc byte[Files.MaximumPathLength + 1];
        var folder = _folder.Bytes;
        var isFolderEnded = folder[^1] is (byte)'/' or (byte)'\\';
        var template = isFolderEnded ? "{0}{1:D6}.png"u8 : "{0}/{1:D6}.png"u8;
        var pathLength = StringUtf8.Format(path, template, 2, folder, frame, default, default, out var isWhole);
        if (!isWhole || pathLength > Files.MaximumPathLength)
        {
            return Error.Create(ErrorCode.OutOfRange, "The path of frame {0}'s picture is longer than {1} bytes."u8, frame, Files.MaximumPathLength);
        }

        var created = Files.CreateWithoutLog(FileFolder.System, path[..pathLength]);
        if (created.IsError)
        {
            return created.Error;
        }

        var writer = created.Value;
        var written = writer.Write(_png.Bytes[..pngLength]);
        writer.Close();
        return written.IsError ? written.Error : Result.Success;
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_folder);
        Memory.Allocator.Free(_pixels);
        Memory.Allocator.Free(_png);
        this = default;
    }
}
