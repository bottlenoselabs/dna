// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int DirectoryEntryTypeOffsetOnMacOS = 20;
    private const int DirectoryEntryTypeOffsetOnLinux = 18;
    private const byte UnknownEntryType = 0;
    private const byte FileEntryType = 8;
    private const byte LinkEntryType = 10;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool ListFilesOnUnix(
        ReadOnlySpan<byte> path,
        Span<byte> names,
        out int length,
        out bool isWhole)
    {
        length = 0;
        isWhole = true;
        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        nint directory;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                directory = Unix.OpenDirectory(pathBytes);
            }
        }

        if (directory == 0)
        {
            return false;
        }

        while (isWhole && TryReadEntryOnUnix(directory, out var name, out var type))
        {
            if (IsFileOnUnix(path, name, type))
            {
                isWhole = TryAddName(name, names, ref length);
            }
        }

        _ = Unix.CloseDirectory(directory);
        return true;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool TryReadEntryOnUnix(
        nint directory,
        out ReadOnlySpan<byte> name,
        out byte type)
    {
        name = default;
        type = UnknownEntryType;
        unsafe
        {
            var entry = Unix.ReadDirectory(directory);
            if (entry == null)
            {
                return false;
            }

            var typeOffset = TargetPlatform.IsMacOS ? DirectoryEntryTypeOffsetOnMacOS : DirectoryEntryTypeOffsetOnLinux;
            type = entry[typeOffset];
            name = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(entry + typeOffset + 1);
        }

        return true;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool IsFileOnUnix(
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> name,
        byte type)
    {
        var length = path.Length + 1 + name.Length;
        if (type is not (UnknownEntryType or LinkEntryType) || length > MaximumPathLength)
        {
            return type == FileEntryType;
        }

        Span<byte> entryPath = stackalloc byte[MaximumPathLength];
        path.CopyTo(entryPath);
        entryPath[path.Length] = (byte)'/';
        name.CopyTo(entryPath[(path.Length + 1)..]);
        return !IsDirectoryOnUnix(entryPath[..length]);
    }
}
