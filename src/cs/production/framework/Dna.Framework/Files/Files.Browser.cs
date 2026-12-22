// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int ReadOnlyFlagInBrowser = 0x04000000;
    private const int OwnerReadWriteOthersReadModeInBrowser = 420;
    private const int SeekEndInBrowser = 2;
    private const int FolderModeInBrowser = 493;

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
                return CreateFileInBrowser(pathBytes, OwnerReadWriteOthersReadModeInBrowser);
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static bool CreateFolderInBrowser(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                if (MakeFolderInBrowser(pathBytes, FolderModeInBrowser) == 0)
                {
                    return true;
                }

                var folder = OpenFolderInBrowser(pathBytes);
                if (folder == 0)
                {
                    return false;
                }

                _ = CloseFolderInBrowser(folder);
                return true;
            }
        }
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
                return OpenFileInBrowser(pathBytes, ReadOnlyFlagInBrowser);
            }
        }
    }

    [SupportedOSPlatform("browser")]
    private static long GetSizeInBrowser(nint file)
    {
        return SeekInBrowser((int)file, 0, SeekEndInBrowser);
    }

    [SupportedOSPlatform("browser")]
    private static int ReadInBrowser(
        nint file,
        Span<byte> destination,
        long offset)
    {
        return Browser.ReadAt((int)file, destination, offset);
    }

    [SupportedOSPlatform("browser")]
    private static bool WriteInBrowser(nint file, ReadOnlySpan<byte> bytes)
    {
        return Browser.Write((int)file, bytes);
    }

    [SupportedOSPlatform("browser")]
    private static void CloseInBrowser(nint file)
    {
        _ = CloseFileInBrowser((int)file);
    }

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "creat")]
    private static unsafe partial int CreateFileInBrowser(
        byte* path,
        int mode);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "lseek")]
    private static safe partial long SeekInBrowser(
        int descriptor,
        long offset,
        int whence);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mkdir")]
    private static unsafe partial int MakeFolderInBrowser(
        byte* path,
        int mode);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "opendir")]
    private static unsafe partial nint OpenFolderInBrowser(byte* path);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "closedir")]
    private static safe partial int CloseFolderInBrowser(nint folder);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "__wasilibc_open_nomode")]
    private static unsafe partial int OpenFileInBrowser(
        byte* path,
        int flags);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    private static safe partial int CloseFileInBrowser(int descriptor);
}
