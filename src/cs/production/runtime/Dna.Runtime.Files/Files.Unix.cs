// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

public static partial class Files
{
    private const int OwnerReadWriteOthersReadMode = 420;
    private const int SeekEnd = 2;
    private const int DirectoryMode = 493;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static nint CreateOnUnix(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return Unix.CreateFile(pathBytes, OwnerReadWriteOthersReadMode);
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool CreateDirectoryOnUnix(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return Unix.CreateDirectory(pathBytes, DirectoryMode) == 0 || IsDirectoryOnUnix(path);
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool IsDirectoryOnUnix(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                var directory = Unix.OpenDirectory(pathBytes);
                if (directory == 0)
                {
                    return false;
                }

                _ = Unix.CloseDirectory(directory);
                return true;
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static nint OpenOnUnix(ReadOnlySpan<byte> path)
    {
        return Unix.OpenFileToRead(path);
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static long GetSizeOnUnix(nint file)
    {
        return Unix.SeekFile((int)file, 0, SeekEnd);
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int ReadOnUnix(
        nint file,
        Span<byte> destination,
        long offset)
    {
        return Unix.ReadFileAt((int)file, destination, offset);
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool WriteOnUnix(nint file, ReadOnlySpan<byte> bytes)
    {
        var length = 0;
        fixed (byte* start = bytes)
        {
            while (length < bytes.Length)
            {
                unsafe
                {
                    var count = Unix.WriteDescriptor((int)file, start + length, bytes.Length - length);
                    if (count <= 0)
                    {
                        return false;
                    }

                    length += (int)count;
                }
            }
        }

        return true;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void CloseOnUnix(nint file)
    {
        _ = Unix.CloseDescriptor((int)file);
    }
}
