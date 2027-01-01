// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

internal static class VulkanTimes
{
    private const int TimestampPeriodOffset = 444;
    private const uint TimestampQuery = 2;
    private const uint Results64Bit = 1;
    private const uint DeviceTimeDomain = 0;
    private const uint ClockMonotonicTimeDomain = 1;
    private const uint PerformanceCounterTimeDomain = 3;
    private const ulong AllCommandsStage = 0x10000;
    private const uint StartQuery = 0;
    private const uint EndQuery = 1;
    private const int QueryCount = 2;
    private const double NanosecondsPerSecond = 1e9;

    private static ulong _validBits;
    private static double _ticksPerTimestamp;

    public static ReadOnlySpan<byte> Extension => "VK_EXT_calibrated_timestamps"u8;

    public static bool IsAvailable { get; private set; }

    private static uint CpuTimeDomain => TargetPlatform.IsWindows ? PerformanceCounterTimeDomain : ClockMonotonicTimeDomain;

    public static bool Find()
    {
        var validBitCount = Vulkan.ReadTimestampValidBitCount();
        var canBeCompared = Vulkan.HasDeviceExtension(Vulkan.PhysicalDevice, Extension) && VulkanFunctions.LoadTimeDomains(Vulkan.Instance);
        IsAvailable = validBitCount != 0 && canBeCompared && HasCpuTimeDomain();
        _validBits = validBitCount >= 64 ? ulong.MaxValue : (1UL << (int)validBitCount) - 1;
        return IsAvailable;
    }

    public static void Load(in VkPhysicalDeviceProperties properties)
    {
        ReadOnlySpan<byte> limits = properties.Rest;
        var nanosecondsPerTimestamp = BinaryPrimitives.ReadSingleLittleEndian(limits[TimestampPeriodOffset..]);
        _ticksPerTimestamp = nanosecondsPerTimestamp * (Stopwatch.Frequency / NanosecondsPerSecond);
        IsAvailable = IsAvailable && VulkanFunctions.LoadTimes(Vulkan.Device);
    }

    public static void Reset()
    {
        IsAvailable = false;
        _validBits = 0;
        _ticksPerTimestamp = 0;
    }

    public static ulong CreateQueries()
    {
        var queryPoolInfo = new VkQueryPoolCreateInfo
        {
            Type = VkStructureType.QueryPoolCreateInfo,
            QueryType = TimestampQuery,
            QueryCount = QueryCount
        };
        ulong queries = 0;
        unsafe
        {
            var result = VulkanFunctions.CreateQueryPool(Vulkan.Device, &queryPoolInfo, null, &queries);
            return result == 0 ? queries : 0;
        }
    }

    public static void DestroyQueries(ulong queries)
    {
        if (queries == 0)
        {
            return;
        }

        unsafe
        {
            VulkanFunctions.DestroyQueryPool(Vulkan.Device, queries, null);
        }
    }

    public static void WriteStart(nint commandBuffer, ulong queries)
    {
        unsafe
        {
            VulkanFunctions.CmdResetQueryPool(commandBuffer, queries, StartQuery, QueryCount);
            VulkanFunctions.CmdWriteTimestamp2(commandBuffer, AllCommandsStage, queries, StartQuery);
        }
    }

    public static void WriteEnd(nint commandBuffer, ulong queries)
    {
        unsafe
        {
            VulkanFunctions.CmdWriteTimestamp2(commandBuffer, AllCommandsStage, queries, EndQuery);
        }
    }

    public static void Read(ulong queries, ref GpuTime time)
    {
        Span<ulong> timestamps = stackalloc ulong[QueryCount];
        fixed (ulong* timestampsPointer = timestamps)
        {
            unsafe
            {
                var result = VulkanFunctions.GetQueryPoolResults(
                    Vulkan.Device,
                    queries,
                    StartQuery,
                    QueryCount,
                    QueryCount * sizeof(ulong),
                    timestampsPointer,
                    sizeof(ulong),
                    Results64Bit);
                if (result != 0)
                {
                    return;
                }
            }
        }

        if (!ReadClocks(out var gpuNow, out var cpuNow))
        {
            return;
        }

        time.StartTicks = ToTicks(timestamps[(int)StartQuery], gpuNow, cpuNow);
        time.EndTicks = ToTicks(timestamps[(int)EndQuery], gpuNow, cpuNow);
    }

    private static long ToTicks(
        ulong timestamp,
        ulong gpuNow,
        ulong cpuNow)
    {
        var elapsedTimestamps = (gpuNow - timestamp) & _validBits;
        return (long)cpuNow - (long)(elapsedTimestamps * _ticksPerTimestamp);
    }

    private static bool ReadClocks(out ulong gpuNow, out ulong cpuNow)
    {
        Span<VkCalibratedTimestampInfo> clocks = stackalloc VkCalibratedTimestampInfo[2];
        clocks[0] = CreateClockInfo(DeviceTimeDomain);
        clocks[1] = CreateClockInfo(CpuTimeDomain);
        Span<ulong> times = stackalloc ulong[2];
        var maximumDeviation = 0UL;
        fixed (VkCalibratedTimestampInfo* clocksPointer = clocks)
        fixed (ulong* timesPointer = times)
        {
            unsafe
            {
                var result = VulkanFunctions.GetCalibratedTimestamps(
                    Vulkan.Device,
                    (uint)clocks.Length,
                    clocksPointer,
                    timesPointer,
                    &maximumDeviation);
                gpuNow = times[0];
                cpuNow = times[1];
                return result == 0;
            }
        }
    }

    private static VkCalibratedTimestampInfo CreateClockInfo(uint timeDomain)
    {
        return new VkCalibratedTimestampInfo
        {
            Type = VkStructureType.CalibratedTimestampInfo,
            TimeDomain = timeDomain
        };
    }

    private static bool HasCpuTimeDomain()
    {
        const int maximumCount = 16;
        Span<uint> timeDomains = stackalloc uint[maximumCount];
        var count = (uint)maximumCount;
        fixed (uint* timeDomainsPointer = timeDomains)
        {
            unsafe
            {
                var result = VulkanFunctions.GetPhysicalDeviceCalibrateableTimeDomains(Vulkan.PhysicalDevice, &count, timeDomainsPointer);
                if (result < 0)
                {
                    return false;
                }
            }
        }

        return timeDomains[..(int)count].Contains(CpuTimeDomain);
    }
}
