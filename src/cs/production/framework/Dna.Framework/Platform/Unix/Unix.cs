// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Unix
{
    private const int ReadOnlyFlag = 0;
    private const int MaximumPathLength = 1024;

    public static int OpenToRead(ReadOnlySpan<byte> path)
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
                return Open(pathBytes, ReadOnlyFlag);
            }
        }
    }

    public static int ReadAt(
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
        var descriptor = OpenToRead(path);
        if (descriptor < 0)
        {
            return -1;
        }

        var length = ReadAt(descriptor, destination, 0);
        _ = Close(descriptor);
        return length;
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "open")]
    public static unsafe partial int Open(
        byte* path,
        int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    public static unsafe partial nint Write(
        int descriptor,
        byte* buffer,
        nint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    public static safe partial int Close(int descriptor);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pread")]
    private static unsafe partial nint ReadPart(
        int descriptor,
        byte* buffer,
        nint count,
        long offset);
}
