// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    private const int LinuxMemoryInfoMaximumSize = 8192;
    private const int LinuxPathLength = 128;
    private const int LinuxNumberLength = 16;
    private const int LinuxMaximumCacheCount = 16;

    private static int _linuxMemoryInfo = -1;

    [SupportedOSPlatform("linux")]
    internal static long GetLinuxMemoryInfoValue(ReadOnlySpan<byte> text, ReadOnlySpan<byte> key)
    {
        while (!text.IsEmpty)
        {
            var end = text.IndexOf((byte)'\n');
            var line = end < 0 ? text : text[..end];
            text = end < 0 ? default : text[(end + 1)..];
            if (!line.StartsWith(key))
            {
                continue;
            }

            var value = line[key.Length..].TrimStart((byte)' ');
            var length = Utf8.ReadInteger(value, out long number);
            if (length == 0)
            {
                return 0;
            }

            return value[length..].TrimStart((byte)' ').StartsWith("kB"u8) ? number * 1024 : number;
        }

        return 0;
    }

    [SupportedOSPlatform("linux")]
    private void GetOnLinux()
    {
        _linuxMemoryInfo = Unix.OpenFileToRead("/proc/meminfo"u8);
        if (_linuxMemoryInfo < 0)
        {
            return;
        }

        Span<byte> text = stackalloc byte[LinuxMemoryInfoMaximumSize];
        text = text[..ReadLinuxMemoryInfo(text)];
        TotalRam = GetLinuxMemoryInfoValue(text, "MemTotal:"u8);
        LargePageSize = GetLinuxMemoryInfoValue(text, "Hugepagesize:"u8);
    }

    [SupportedOSPlatform("linux")]
    private static long GetAvailableRamOnLinux()
    {
        Span<byte> text = stackalloc byte[LinuxMemoryInfoMaximumSize];
        return GetLinuxMemoryInfoValue(text[..ReadLinuxMemoryInfo(text)], "MemAvailable:"u8);
    }

    [SupportedOSPlatform("linux")]
    private static int ReadLinuxMemoryInfo(Span<byte> text)
    {
        return Math.Max(Unix.ReadFileAt(_linuxMemoryInfo, text, 0), 0);
    }

    [SupportedOSPlatform("linux")]
    private static int ReadCacheLineSizeOnLinux()
    {
        var largest = 0;
        for (var cache = 0; cache < LinuxMaximumCacheCount; cache++)
        {
            largest = Math.Max(largest, ReadLinuxCacheLineSize(cache));
        }

        return largest;
    }

    [SupportedOSPlatform("linux")]
    private static int ReadLinuxCacheLineSize(int cache)
    {
        Span<byte> path = stackalloc byte[LinuxPathLength];
        var length = Strings.Format(
            path,
            "/sys/devices/system/cpu/cpu0/cache/index{0}/coherency_line_size"u8,
            1,
            cache,
            default,
            default,
            default,
            out _);
        Span<byte> number = stackalloc byte[LinuxNumberLength];
        number = number[..Math.Max(Unix.ReadFile(path[..length], number), 0)];
        return Utf8.ReadInteger(number, out int size) > 0 ? size : 0;
    }
}
