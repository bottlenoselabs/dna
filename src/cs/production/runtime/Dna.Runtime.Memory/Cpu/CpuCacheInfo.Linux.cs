// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal partial struct CpuCacheInfo
{
    private const int LinuxPathLength = 128;
    private const int LinuxValueLength = 256;
    private const int LinuxMaximumCacheCount = 16;

    [SupportedOSPlatform("linux")]
    private void GetOnLinux()
    {
        Span<byte> path = stackalloc byte[LinuxPathLength];
        Span<byte> value = stackalloc byte[LinuxValueLength];
        GetLinuxCaches(GetLinuxPerformanceCpu(path, value), path, value);
    }

    [SupportedOSPlatform("linux")]
    private static int GetLinuxPerformanceCpu(Span<byte> path, Span<byte> value)
    {
        var intelPerformanceCpu = GetFirstInLinuxList(ReadLinuxText("/sys/devices/cpu_core/cpus"u8, value));
        if (intelPerformanceCpu >= 0)
        {
            return intelPerformanceCpu;
        }

        var possible = ReadLinuxText("/sys/devices/system/cpu/possible"u8, value);
        var lastCpu = possible.IsEmpty ? Environment.ProcessorCount - 1 : GetLastInLinuxList(possible);
        var performanceCpu = 0;
        var highestCapacity = -1;
        for (var cpu = 0; cpu <= lastCpu; cpu++)
        {
            var hasCaches = !ReadLinuxCpuText(path, "/sys/devices/system/cpu/cpu{0}/cache/index{1}/level"u8, cpu, 0, value).IsEmpty;
            var capacity = ParseLinuxNumber(ReadLinuxCpuText(path, "/sys/devices/system/cpu/cpu{0}/cpu_capacity"u8, cpu, 0, value));
            if (hasCaches && capacity > highestCapacity)
            {
                highestCapacity = capacity;
                performanceCpu = cpu;
            }
        }

        return performanceCpu;
    }

    [SupportedOSPlatform("linux")]
    private void GetLinuxCaches(
        int cpu,
        Span<byte> path,
        Span<byte> value)
    {
        for (var index = 0; index < LinuxMaximumCacheCount; index++)
        {
            var level = ParseLinuxNumber(ReadLinuxCpuText(path, "/sys/devices/system/cpu/cpu{0}/cache/index{1}/level"u8, cpu, index, value));
            if (level == 0)
            {
                break;
            }

            var lineSize = ParseLinuxNumber(ReadLinuxCpuText(path, "/sys/devices/system/cpu/cpu{0}/cache/index{1}/coherency_line_size"u8, cpu, index, value));
            LineSize = Math.Max(LineSize, lineSize);
            var size = ParseLinuxSize(ReadLinuxCpuText(path, "/sys/devices/system/cpu/cpu{0}/cache/index{1}/size"u8, cpu, index, value));
            var type = ReadLinuxCpuText(path, "/sys/devices/system/cpu/cpu{0}/cache/index{1}/type"u8, cpu, index, value);
            var isData = type.SequenceEqual("Data"u8);
            var isDataOrUnified = isData || type.SequenceEqual("Unified"u8);
            if (level == 1 && isData)
            {
                L1DataSize = size;
            }
            else if (level == 2 && isDataOrUnified)
            {
                L2Size = size;
            }
            else if (level == 3 && isDataOrUnified)
            {
                L3Size = size;
            }
        }
    }

    [SupportedOSPlatform("linux")]
    private static Span<byte> ReadLinuxCpuText(
        Span<byte> path,
        ReadOnlySpan<byte> template,
        int cpu,
        int index,
        Span<byte> destination)
    {
        var length = Strings.Format(path, template, 2, cpu, index, default, default, out var isWhole);
        return isWhole ? ReadLinuxText(path[..length], destination) : default;
    }

    [SupportedOSPlatform("linux")]
    private static Span<byte> ReadLinuxText(
        ReadOnlySpan<byte> path,
        Span<byte> destination)
    {
        var length = Unix.ReadFile(path, destination);
        return length <= 0 ? default : destination[..length].Trim(" \t\r\n"u8);
    }

    [SupportedOSPlatform("linux")]
    private static int GetFirstInLinuxList(ReadOnlySpan<byte> list)
    {
        return Utf8.ReadInteger(list, out int first) > 0 ? first : -1;
    }

    [SupportedOSPlatform("linux")]
    private static int GetLastInLinuxList(ReadOnlySpan<byte> list)
    {
        var start = list.LastIndexOfAny((byte)',', (byte)'-') + 1;
        return Utf8.ReadInteger(list[start..], out int last) > 0 ? last : Environment.ProcessorCount - 1;
    }

    [SupportedOSPlatform("linux")]
    private static int ParseLinuxNumber(ReadOnlySpan<byte> text)
    {
        return !text.IsEmpty && Utf8.ReadInteger(text, out int number) == text.Length ? number : 0;
    }

    [SupportedOSPlatform("linux")]
    private static long ParseLinuxSize(ReadOnlySpan<byte> text)
    {
        if (text.IsEmpty)
        {
            return 0;
        }

        var multiplier = text[^1] switch
        {
            (byte)'K' => 1024L,
            (byte)'M' => 1024L * 1024,
            (byte)'G' => 1024L * 1024 * 1024,
            _ => 1L,
        };

        var number = multiplier == 1 ? text : text[..^1];
        return !number.IsEmpty && Utf8.ReadInteger(number, out long size) == number.Length ? size * multiplier : 0;
    }
}
