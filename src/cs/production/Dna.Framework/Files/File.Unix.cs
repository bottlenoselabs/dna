// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct File
{
    private const int ReadOnlyFlag = 0;
    private const int OwnerReadWriteOthersReadMode = 420;
    private const int SeekEnd = 2;
    private const int FolderMode = 493;

    [UnsupportedOSPlatform("windows")]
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

    [UnsupportedOSPlatform("windows")]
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

    [UnsupportedOSPlatform("windows")]
    private static nint OpenOnUnix(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return OpenFile(pathBytes, ReadOnlyFlag);
            }
        }
    }

    [UnsupportedOSPlatform("windows")]
    private static long GetSizeOnUnix(nint file)
    {
        return Seek((int)file, 0, SeekEnd);
    }

    [UnsupportedOSPlatform("windows")]
    private static int ReadOnUnix(
        nint file,
        Span<byte> destination,
        long offset)
    {
        var length = 0;
        fixed (byte* start = destination)
        {
            while (length < destination.Length)
            {
                unsafe
                {
                    var count = ReadFile((int)file, start + length, destination.Length - length, offset + length);
                    if (count < 0)
                    {
                        return -1;
                    }

                    if (count == 0)
                    {
                        return length;
                    }

                    length += (int)count;
                }
            }
        }

        return length;
    }

    [UnsupportedOSPlatform("windows")]
    private static bool WriteOnUnix(nint file, ReadOnlySpan<byte> bytes)
    {
        var length = 0;
        fixed (byte* start = bytes)
        {
            while (length < bytes.Length)
            {
                unsafe
                {
                    var count = WriteFile((int)file, start + length, bytes.Length - length);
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

    [UnsupportedOSPlatform("windows")]
    private static void CloseOnUnix(nint file)
    {
        _ = CloseFile((int)file);
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "creat")]
    private static unsafe partial int CreateFile(
        byte* path,
        int mode);

    [LibraryImport(NativeLibraries.C, EntryPoint = "open")]
    private static unsafe partial int OpenFile(
        byte* path,
        int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "lseek")]
    private static safe partial long Seek(
        int descriptor,
        long offset,
        int whence);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pread")]
    private static unsafe partial nint ReadFile(
        int descriptor,
        byte* buffer,
        nint count,
        long offset);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    private static unsafe partial nint WriteFile(
        int descriptor,
        byte* buffer,
        nint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "mkdir")]
    private static unsafe partial int MakeFolder(
        byte* path,
        int mode);

    [LibraryImport(NativeLibraries.C, EntryPoint = "opendir")]
    private static unsafe partial nint OpenFolder(byte* path);

    [LibraryImport(NativeLibraries.C, EntryPoint = "closedir")]
    private static safe partial int CloseFolder(nint folder);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    private static safe partial int CloseFile(int descriptor);
}
