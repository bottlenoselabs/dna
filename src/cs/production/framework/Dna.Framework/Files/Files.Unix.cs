// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int OwnerReadWriteOthersReadMode = 420;
    private const int SeekEnd = 2;
    private const int FolderMode = 493;

    [SupportedOSPlatform("browser")]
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
                return CreateFile(pathBytes, OwnerReadWriteOthersReadMode);
            }
        }
    }

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool CreateFolderOnUnix(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                if (MakeFolder(pathBytes, FolderMode) == 0)
                {
                    return true;
                }

                var folder = OpenFolder(pathBytes);
                if (folder == 0)
                {
                    return false;
                }

                _ = CloseFolder(folder);
                return true;
            }
        }
    }

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static nint OpenOnUnix(ReadOnlySpan<byte> path)
    {
        return Unix.OpenToRead(path);
    }

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static long GetSizeOnUnix(nint file)
    {
        return Seek((int)file, 0, SeekEnd);
    }

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int ReadOnUnix(
        nint file,
        Span<byte> destination,
        long offset)
    {
        return Unix.ReadAt((int)file, destination, offset);
    }

    [SupportedOSPlatform("browser")]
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
                    var count = Unix.Write((int)file, start + length, bytes.Length - length);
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

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void CloseOnUnix(nint file)
    {
        _ = Unix.Close((int)file);
    }

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "creat")]
    private static unsafe partial int CreateFile(
        byte* path,
        int mode);

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "lseek")]
    private static safe partial long Seek(
        int descriptor,
        long offset,
        int whence);

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mkdir")]
    private static unsafe partial int MakeFolder(
        byte* path,
        int mode);

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "opendir")]
    private static unsafe partial nint OpenFolder(byte* path);

    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "closedir")]
    private static safe partial int CloseFolder(nint folder);
}
