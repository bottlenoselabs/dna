// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal partial struct CpuCacheInfo
{
    private const int RelationCache = 2;
    private const int CacheUnified = 0;
    private const int CacheData = 2;

    private const int EntryHeaderSize = 8;

    [SupportedOSPlatform("windows")]
    private void GetOnWindows()
    {
        var length = GetWindowsCachesLength();
        if (length == 0)
        {
            return;
        }

        unsafe
        {
            var buffer = (byte*)NativeMemory.Alloc(length);
            unsafe
            {
                if (Kernel32.GetProcessorInformation(RelationCache, buffer, &length) != 0)
                {
                    ReadWindowsCaches(new ReadOnlySpan<byte>(buffer, (int)length));
                }
            }

            NativeMemory.Free(buffer);
        }
    }

    [SupportedOSPlatform("windows")]
    private void ReadWindowsCaches(ReadOnlySpan<byte> entries)
    {
        while (entries.Length >= EntryHeaderSize)
        {
            var relationship = BinaryPrimitives.ReadInt32LittleEndian(entries);
            var size = BinaryPrimitives.ReadInt32LittleEndian(entries[sizeof(int)..]);
            if (size < EntryHeaderSize || size > entries.Length)
            {
                break;
            }

            var entry = entries[EntryHeaderSize..size];
            if (relationship == RelationCache && entry.Length >= 12)
            {
                AddWindowsCache(entry);
            }

            entries = entries[size..];
        }
    }

    [SupportedOSPlatform("windows")]
    private void AddWindowsCache(ReadOnlySpan<byte> cache)
    {
        var level = cache[0];
        var lineSize = BinaryPrimitives.ReadUInt16LittleEndian(cache[2..]);
        var size = BinaryPrimitives.ReadUInt32LittleEndian(cache[4..]);
        var type = BinaryPrimitives.ReadInt32LittleEndian(cache[8..]);
        LineSize = Math.Max(LineSize, lineSize);
        if (level == 1 && type == CacheData)
        {
            L1DataSize = Math.Max(L1DataSize, size);
        }
        else if (level == 2 && type is CacheData or CacheUnified)
        {
            L2Size = Math.Max(L2Size, size);
        }
        else if (level == 3 && type is CacheData or CacheUnified)
        {
            L3Size = Math.Max(L3Size, size);
        }
    }

    [SupportedOSPlatform("windows")]
    private static uint GetWindowsCachesLength()
    {
        uint length = 0;
        unsafe
        {
            _ = Kernel32.GetProcessorInformation(RelationCache, null, &length);
        }
        return length;
    }
}
