// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Unix
{
    private const int ReadOnlyFlag = 0;
    private const int MaximumPathLength = 1024;
    private const int MaximumFunctionNameLength = 256;
    private const int BindNowFlag = 2;
    private const int LocalFlagOnMacOS = 4;

    public static int OpenFileToRead(ReadOnlySpan<byte> path)
    {
        if (path.Length > MaximumPathLength)
        {
            return -1;
        }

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

    public static int ReadFileAt(
        int descriptor,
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
                    var count = ReadPart(descriptor, start + length, destination.Length - length, offset + length);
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

    public static int ReadFile(ReadOnlySpan<byte> path, Span<byte> destination)
    {
        var descriptor = OpenFileToRead(path);
        if (descriptor < 0)
        {
            return -1;
        }

        var length = ReadFileAt(descriptor, destination, 0);
        _ = CloseDescriptor(descriptor);
        return length;
    }

    public static nint OpenLibrary(ReadOnlySpan<byte> path)
    {
        if (path.Length > MaximumPathLength)
        {
            return 0;
        }

        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        var flags = TargetPlatform.IsMacOS ? BindNowFlag | LocalFlagOnMacOS : BindNowFlag;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return OpenLibrary(pathBytes, flags);
            }
        }
    }

    public static nint FindFunction(nint library, ReadOnlySpan<byte> name)
    {
        if (name.Length > MaximumFunctionNameLength)
        {
            return 0;
        }

        Span<byte> terminated = stackalloc byte[MaximumFunctionNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* nameBytes = terminated)
        {
            unsafe
            {
                return FindSymbol(library, nameBytes);
            }
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "open")]
    public static unsafe partial int OpenFile(
        byte* path,
        int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    public static unsafe partial nint WriteDescriptor(
        int descriptor,
        byte* buffer,
        nint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    public static safe partial int CloseDescriptor(int descriptor);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "getpagesize")]
    public static safe partial int GetPageSize();

    [LibraryImport(NativeLibraries.C, EntryPoint = "pread")]
    private static unsafe partial nint ReadPart(
        int descriptor,
        byte* buffer,
        nint count,
        long offset);

    [LibraryImport(NativeLibraries.C, EntryPoint = "dlopen")]
    private static unsafe partial nint OpenLibrary(byte* path, int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "dlsym")]
    private static unsafe partial nint FindSymbol(nint library, byte* name);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_init")]
    public static unsafe partial int InitializeThreadAttributes(ThreadAttributes* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_destroy")]
    public static unsafe partial int DestroyThreadAttributes(ThreadAttributes* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_setstacksize")]
    public static unsafe partial int SetThreadStackSize(
        ThreadAttributes* attributes,
        nuint size);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_create")]
    public static unsafe partial int CreateThread(
        nint* thread,
        ThreadAttributes* attributes,
        delegate* unmanaged<nint, nint> function,
        nint argument);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_join")]
    public static safe partial int JoinThread(
        nint thread,
        nint result);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "nanosleep")]
    public static unsafe partial int Sleep(
        ThreadSleepTime* time,
        ThreadSleepTime* remaining);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "creat")]
    public static unsafe partial int CreateFile(
        byte* path,
        int mode);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "lseek")]
    public static safe partial long SeekFile(
        int descriptor,
        long offset,
        int whence);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mkdir")]
    public static unsafe partial int CreateDirectory(
        byte* path,
        int mode);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "opendir")]
    public static unsafe partial nint OpenDirectory(byte* path);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "closedir")]
    public static safe partial int CloseDirectory(nint directory);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "readlink")]
    public static unsafe partial nint ReadLink(
        byte* path,
        byte* destination,
        nint size);
}
