// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct File
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint ShareRead = 1;
    private const uint CreateAlways = 2;
    private const uint OpenExisting = 3;
    private const uint NormalAttributes = 0x80;
    private const int MaximumChunk = 1 << 30;
    private const uint InvalidAttributes = uint.MaxValue;
    private const uint FolderAttribute = 0x10;

    [SupportedOSPlatform("windows")]
    private static nint CreateOnWindows(ReadOnlySpan<byte> path)
    {
        return OpenWindowsFile(path, GenericWrite, CreateAlways);
    }

    [SupportedOSPlatform("windows")]
    private static bool CreateFolderOnWindows(ReadOnlySpan<byte> path)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        var length = StringUtf8.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                if (CreateWindowsFolder(start, 0) != 0)
                {
                    return true;
                }

                var attributes = GetFileAttributes(start);
                return attributes != InvalidAttributes && (attributes & FolderAttribute) != 0;
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static nint OpenOnWindows(ReadOnlySpan<byte> path)
    {
        return OpenWindowsFile(path, GenericRead, OpenExisting);
    }

    [SupportedOSPlatform("windows")]
    private static nint OpenWindowsFile(
        ReadOnlySpan<byte> path,
        uint access,
        uint disposition)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        var length = StringUtf8.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                return CreateWindowsFile(start, access, ShareRead, 0, disposition, NormalAttributes, 0);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static long GetSizeOnWindows(nint file)
    {
        long size;
        unsafe
        {
            return GetFileSize(file, &size) == 0 ? -1 : size;
        }
    }

    [SupportedOSPlatform("windows")]
    private static int ReadOnWindows(
        nint file,
        Span<byte> destination,
        long offset)
    {
        var size = GetSizeOnWindows(file);
        if (size < 0)
        {
            return -1;
        }

        var end = (int)Math.Clamp(size - offset, 0, destination.Length);
        var length = 0;
        fixed (byte* start = destination)
        {
            while (length < end)
            {
                var position = (ulong)(offset + length);
                var overlapped = new FileOverlapped
                {
                    Offset = (uint)position,
                    OffsetHigh = (uint)(position >> 32)
                };
                uint count;
                unsafe
                {
                    var request = (uint)Math.Min(end - length, MaximumChunk);
                    if (ReadWindowsFile(file, start + length, request, &count, &overlapped) == 0)
                    {
                        return -1;
                    }
                }

                if (count == 0)
                {
                    return length;
                }

                length += (int)count;
            }
        }

        return length;
    }

    [SupportedOSPlatform("windows")]
    private static bool WriteOnWindows(nint file, ReadOnlySpan<byte> bytes)
    {
        var length = 0;
        fixed (byte* start = bytes)
        {
            while (length < bytes.Length)
            {
                uint count;
                unsafe
                {
                    var request = (uint)Math.Min(bytes.Length - length, MaximumChunk);
                    if (WriteWindowsFile(file, start + length, request, &count, 0) == 0 || count == 0)
                    {
                        return false;
                    }
                }

                length += (int)count;
            }
        }

        return true;
    }

    [SupportedOSPlatform("windows")]
    private static void CloseOnWindows(nint file)
    {
        _ = CloseHandle(file);
    }

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateFileW")]
    private static unsafe partial nint CreateWindowsFile(
        char* path,
        uint access,
        uint share,
        nint security,
        uint disposition,
        uint attributes,
        nint template);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateDirectoryW")]
    private static unsafe partial int CreateWindowsFolder(
        char* path,
        nint security);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetFileAttributesW")]
    private static unsafe partial uint GetFileAttributes(char* path);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetFileSizeEx")]
    private static unsafe partial int GetFileSize(
        nint file,
        long* size);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "ReadFile")]
    private static unsafe partial int ReadWindowsFile(
        nint file,
        byte* buffer,
        uint count,
        uint* read,
        FileOverlapped* overlapped);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteFile")]
    private static unsafe partial int WriteWindowsFile(
        nint file,
        byte* buffer,
        uint count,
        uint* written,
        nint overlapped);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CloseHandle")]
    private static safe partial int CloseHandle(nint file);
}
