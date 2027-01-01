// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    private const int RelationCache = 2;
    private const int WindowsEntryHeaderSize = 8;
    private const int WindowsLineBytesOffset = WindowsEntryHeaderSize + 2;

    [SupportedOSPlatform("windows")]
    private void GetOnWindows()
    {
        LargePageSize = (long)Kernel32.GetMinimumLargePageSize();
        var status = GetMemoryStatus();
        TotalRam = (long)status.TotalPhys;
    }

    [SupportedOSPlatform("windows")]
    private static long GetAvailableRamOnWindows()
    {
        return (long)GetMemoryStatus().AvailPhys;
    }

    [SupportedOSPlatform("windows")]
    private static int GetPageSizeOnWindows()
    {
        SystemInfo info;
        unsafe
        {
            Kernel32.GetSystemInfo(&info);
        }

        return (int)info.PageSize;
    }

    [SupportedOSPlatform("windows")]
    private static MemoryStatusEx GetMemoryStatus()
    {
        var status = new MemoryStatusEx { Length = (uint)sizeof(MemoryStatusEx) };
        unsafe
        {
            return Kernel32.GetMemoryStatus(&status) != 0 ? status : default;
        }
    }

    [SupportedOSPlatform("windows")]
    private static int ReadCacheLineSizeOnWindows()
    {
        var length = GetWindowsCachesLength();
        if (length == 0)
        {
            return 0;
        }

        var largest = 0;
        unsafe
        {
            var buffer = (byte*)NativeMemory.Alloc(length);
            if (Kernel32.GetProcessorInformation(RelationCache, buffer, &length) != 0)
            {
                largest = GetLargestWindowsCacheLineSize(new ReadOnlySpan<byte>(buffer, (int)length));
            }

            NativeMemory.Free(buffer);
        }

        return largest;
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

    [SupportedOSPlatform("windows")]
    private static int GetLargestWindowsCacheLineSize(ReadOnlySpan<byte> entries)
    {
        var largest = 0;
        while (entries.Length >= WindowsEntryHeaderSize)
        {
            var size = BinaryPrimitives.ReadInt32LittleEndian(entries[sizeof(int)..]);
            if (size < WindowsLineBytesOffset + sizeof(ushort) || size > entries.Length)
            {
                break;
            }

            var lineSize = BinaryPrimitives.ReadUInt16LittleEndian(entries[WindowsLineBytesOffset..]);
            largest = Math.Max(largest, lineSize);
            entries = entries[size..];
        }

        return largest;
    }
}
