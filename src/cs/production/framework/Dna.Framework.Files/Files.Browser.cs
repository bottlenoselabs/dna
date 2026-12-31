// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int ReadOnlyFlagInBrowser = 0x04000000;
    private const int OwnerReadWriteOthersReadModeInBrowser = 420;
    private const int SeekEndInBrowser = 2;
    private const int DirectoryModeInBrowser = 493;

    [SupportedOSPlatform("browser")]
    private static nint CreateInBrowser(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return Browser.CreateFile(pathBytes, OwnerReadWriteOthersReadModeInBrowser);
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static bool MoveInBrowser(ReadOnlySpan<byte> path, ReadOnlySpan<byte> newPath)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        Span<byte> newTerminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        newPath.CopyTo(newTerminated);
        terminated[path.Length] = 0;
        newTerminated[newPath.Length] = 0;
        fixed (byte* pathBytes = terminated)
        fixed (byte* newPathBytes = newTerminated)
        {
            unsafe
            {
                return Browser.MoveFile(pathBytes, newPathBytes) == 0;
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static bool FlushInBrowser(nint file)
    {
        return Browser.FlushFile((int)file) == 0;
    }

    [SupportedOSPlatform("browser")]
    private static void DeleteInBrowser(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                _ = Browser.DeleteFile(pathBytes);
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static bool CreateDirectoryInBrowser(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                if (Browser.CreateDirectory(pathBytes, DirectoryModeInBrowser) == 0)
                {
                    return true;
                }

                var directory = Browser.OpenDirectory(pathBytes);
                if (directory == 0)
                {
                    return false;
                }

                _ = Browser.CloseDirectory(directory);
                return true;
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static bool ExistsInBrowser(ReadOnlySpan<byte> path)
    {
        var file = OpenInBrowser(path);
        if (file == None)
        {
            return false;
        }

        CloseOpened(file);
        return true;
    }

    [SupportedOSPlatform("browser")]
    private static nint OpenInBrowser(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return Browser.OpenFile(pathBytes, ReadOnlyFlagInBrowser);
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static long GetSizeInBrowser(nint file)
    {
        return Browser.SeekFile((int)file, 0, SeekEndInBrowser);
    }

    [SupportedOSPlatform("browser")]
    private static int ReadInBrowser(
        nint file,
        Span<byte> destination,
        long offset)
    {
        return Browser.ReadFileAt((int)file, destination, offset);
    }

    [SupportedOSPlatform("browser")]
    private static bool WriteInBrowser(nint file, ReadOnlySpan<byte> bytes)
    {
        return Browser.WriteDescriptor((int)file, bytes);
    }

    [SupportedOSPlatform("browser")]
    private static void CloseInBrowser(nint file)
    {
        _ = Browser.CloseFile((int)file);
    }
}
