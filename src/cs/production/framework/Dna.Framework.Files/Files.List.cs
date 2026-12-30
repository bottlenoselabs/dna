// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    public static Result<int> ListFiles(
        FileFolder folder,
        StringSpan path,
        Span<byte> names)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var pathLength = WritePath(
            folder,
            path,
            ErrorCode.FileUnreadable,
            systemPath,
            out var error);
        if (pathLength < 0)
        {
            return new Result<int>(error);
        }

        if (TargetPlatform.IsBrowser)
        {
            return new Error(ErrorCode.NotSupported, "A browser can't list the files in a folder."u8);
        }

        var length = 0;
        var isOpened = false;
        var isWhole = false;
        if (TargetPlatform.IsWindows)
        {
            isOpened = ListFilesOnWindows(systemPath[..pathLength], names, out length, out isWhole);
        }
        else if (TargetPlatform.IsUnix)
        {
            isOpened = ListFilesOnUnix(systemPath[..pathLength], names, out length, out isWhole);
        }

        if (!isOpened)
        {
            return Error.Create(ErrorCode.FileMissing, "The folder '{0}' couldn't be opened."u8, path);
        }

        if (!isWhole)
        {
            return Error.Create(ErrorCode.OutOfRange, "The names of the files in the folder '{0}' are longer than {1} bytes."u8, path, names.Length);
        }

        return new Result<int>(length);
    }

    private static bool TryAddName(
        ReadOnlySpan<byte> name,
        Span<byte> names,
        ref int length)
    {
        if (name.Length >= names.Length - length)
        {
            return false;
        }

        name.CopyTo(names[length..]);
        length += name.Length;
        names[length] = 0;
        length++;
        return true;
    }
}
