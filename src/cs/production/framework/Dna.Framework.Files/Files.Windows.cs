// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint ShareRead = 1;
    private const uint ShareWrite = 2;
    private const uint CreateAlways = 2;
    private const uint OpenExisting = 3;
    private const uint ReplaceExisting = 1;
    private const uint NormalAttributes = 0x80;
    private const int MaximumChunk = 1 << 30;
    private const uint InvalidAttributes = uint.MaxValue;
    private const uint DirectoryAttribute = 0x10;

    [SupportedOSPlatform("windows")]
    private static nint CreateOnWindows(ReadOnlySpan<byte> path)
    {
        return OpenWindowsFile(
            path,
            GenericWrite,
            ShareRead,
            CreateAlways);
    }

    [SupportedOSPlatform("windows")]
    private static bool MoveOnWindows(ReadOnlySpan<byte> path, ReadOnlySpan<byte> newPath)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        Span<char> newText = stackalloc char[MaximumPathLength + 1];
        var length = Utf16.Write(path, text, out _);
        var newLength = Utf16.Write(newPath, newText, out _);
        text[length] = '\0';
        newText[newLength] = '\0';
        fixed (char* start = text)
        fixed (char* newStart = newText)
        {
            unsafe
            {
                return Kernel32.MoveFile(start, newStart, ReplaceExisting) != 0;
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool FlushOnWindows(nint file)
    {
        return Kernel32.FlushFile(file) != 0;
    }

    [SupportedOSPlatform("windows")]
    private static void DeleteOnWindows(ReadOnlySpan<byte> path)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        var length = Utf16.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                _ = Kernel32.DeleteFile(start);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool CreateDirectoryOnWindows(ReadOnlySpan<byte> path)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        var length = Utf16.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                return Kernel32.CreateDirectory(start, 0) != 0 || IsDirectoryOnWindows(path);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool IsDirectoryOnWindows(ReadOnlySpan<byte> path)
    {
        var attributes = GetAttributesOnWindows(path);
        return attributes != InvalidAttributes && (attributes & DirectoryAttribute) != 0;
    }

    [SupportedOSPlatform("windows")]
    private static bool ExistsOnWindows(ReadOnlySpan<byte> path)
    {
        var attributes = GetAttributesOnWindows(path);
        return attributes != InvalidAttributes && (attributes & DirectoryAttribute) == 0;
    }

    [SupportedOSPlatform("windows")]
    private static uint GetAttributesOnWindows(ReadOnlySpan<byte> path)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        var length = Utf16.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                return Kernel32.GetFileAttributes(start);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static nint OpenOnWindows(ReadOnlySpan<byte> path)
    {
        return OpenWindowsFile(
            path,
            GenericRead,
            ShareRead | ShareWrite,
            OpenExisting);
    }

    [SupportedOSPlatform("windows")]
    private static nint OpenWindowsFile(
        ReadOnlySpan<byte> path,
        uint access,
        uint share,
        uint disposition)
    {
        Span<char> text = stackalloc char[MaximumPathLength + 1];
        var length = Utf16.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                return Kernel32.CreateFile(start, access, share, 0, disposition, NormalAttributes, 0);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static long GetSizeOnWindows(nint file)
    {
        long size;
        unsafe
        {
            return Kernel32.GetFileSize(file, &size) == 0 ? -1 : size;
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
                    if (Kernel32.ReadFile(file, start + length, request, &count, &overlapped) == 0)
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
                    if (Kernel32.WriteHandle(file, start + length, request, &count, 0) == 0 || count == 0)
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
        _ = Kernel32.CloseHandle(file);
    }
}
