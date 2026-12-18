// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    private const int LinuxMemoryInfoMaximumSize = 8192;

    private static FileReader _linuxMemoryInfo;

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
            var length = StringUtf8.ReadInteger(value, out long number);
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
        var opened = Files.OpenWithoutLog(FileFolder.System, "/proc/meminfo"u8);
        if (opened.IsError)
        {
            return;
        }

        _linuxMemoryInfo = opened.Value;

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
        var read = _linuxMemoryInfo.Read(text, 0);
        return read.IsError ? 0 : read.Value;
    }
}
