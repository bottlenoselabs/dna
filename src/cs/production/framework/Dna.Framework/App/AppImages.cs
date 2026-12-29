// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AppImages
{
    private AppImageWriter _writer;
    private StringBounded _folder;
    private long _interval;

    public readonly bool IsAlive => _writer.IsAlive;

    public static bool IsPossible(bool hasWindow)
    {
        return !hasWindow && GpuDevice.Api != GpuApi.None;
    }

    public static Result Create(
        StringSpan folder,
        long interval,
        GpuTexture renderTarget,
        out AppImages images)
    {
        images = default;
        var writerCreated = AppImageWriter.Create(renderTarget, out images._writer);
        if (writerCreated.IsError)
        {
            return writerCreated.Error;
        }

        images._interval = Math.Max(interval, 1);
        images._folder = StringBounded.Create(Memory.Allocator, folder.Length);
        if (!images._folder.Append(folder))
        {
            images.Destroy();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's images."u8);
        }

        var folderCreated = Files.CreateFolder(FileFolder.System, folder);
        if (folderCreated.IsError)
        {
            images.Destroy();
            return folderCreated.Error;
        }

        return Result.Success;
    }

    public Result Resize(GpuTexture renderTarget)
    {
        return _writer.Resize(renderTarget);
    }

    public readonly bool IsDue(long frame)
    {
        return IsAlive && frame % _interval == 0;
    }

    public readonly Result Write(long frame, GpuTexture renderTarget)
    {
        Span<byte> path = stackalloc byte[Files.MaximumPathLength + 1];
        var isFolderEnded = _folder.AsUtf8()[^1] is (byte)'/' or (byte)'\\';
        var template = isFolderEnded ? "{0}{1:D6}.png"u8 : "{0}/{1:D6}.png"u8;
        var pathLength = Strings.Format(path, template, 2, _folder, frame, default, default, out var isWhole);
        if (!isWhole || pathLength > Files.MaximumPathLength)
        {
            return Error.Create(ErrorCode.OutOfRange, "The path of frame {0}'s image is longer than {1} bytes."u8, frame, Files.MaximumPathLength);
        }

        var created = Files.CreateWithoutLog(FileFolder.System, path[..pathLength]);
        if (created.IsError)
        {
            return created.Error;
        }

        var file = created.Value;
        var written = file.Write(_writer.WritePng(renderTarget));
        file.Close();
        return written.IsError ? written.Error : Result.Success;
    }

    public void Destroy()
    {
        _writer.Destroy();
        _folder.Destroy();
        this = default;
    }
}
