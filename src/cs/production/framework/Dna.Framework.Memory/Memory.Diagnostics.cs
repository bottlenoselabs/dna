// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text.Json;

namespace bottlenoselabs.Dna.Framework;

public static partial class Memory
{
    private const int MostUsedCallSiteCount = 8;

    public static int AllocatorCount
    {
        get
        {
            var count = 0;
            for (var id = 1u; id <= MemoryRegistryFunctions.GetHighestAllocatorId(); id++)
            {
                count += MemoryRegistryFunctions.TryGetAllocatorId(id, out _) ? 1 : 0;
            }

            return count;
        }
    }

    public static int GetStatistics(Span<MemoryAllocatorStatistics> destination)
    {
        var count = 0;
        for (var id = 1u; id <= MemoryRegistryFunctions.GetHighestAllocatorId() && count < destination.Length; id++)
        {
            if (MemoryRegistryFunctions.TryGetAllocatorId(id, out _))
            {
                GetStatistics(id, out destination[count++]);
            }
        }

        return count;
    }

    public static void WriteJson(Utf8JsonWriter writer)
    {
        var cpu = Cpu;
        writer.WriteStartObject();
        writer.WriteNumber("size"u8, Size);
        writer.WriteNumber("givenBudgetBytes"u8, GivenBudgetBytes);
        writer.WriteNumber("minimumSize"u8, MinimumSize);
        writer.WriteBoolean("isStruggling"u8, IsStruggling);
        writer.WriteStartObject("cpu"u8);
        writer.WriteNumber("totalRam"u8, cpu.TotalRam);
        writer.WriteNumber("availableRam"u8, cpu.GetAvailableRam());
        writer.WriteNumber("pageSize"u8, cpu.PageSize);
        writer.WriteNumber("largePageSize"u8, cpu.LargePageSize);
        writer.WriteNumber("cacheLineSize"u8, cpu.CacheLineSize);
        writer.WriteNumber("l1DataCacheSize"u8, cpu.L1DataCacheSize);
        writer.WriteNumber("l2CacheSize"u8, cpu.L2CacheSize);
        writer.WriteNumber("l3CacheSize"u8, cpu.L3CacheSize);
        writer.WriteBoolean("isSharedWithGpu"u8, cpu.IsSharedWithGpu);
        writer.WriteEndObject();
        writer.WriteStartArray("budgets"u8);
        var budgets = Budgets;
        for (var i = 0; i < budgets.Length; i++)
        {
            ref readonly var budget = ref budgets[i];
            writer.WriteStartObject();
            writer.WriteString("name"u8, budget.Name.AsUtf8());
            writer.WriteNumber("limit"u8, budget.Limit);
            writer.WriteNumber("allocated"u8, budget.Allocated);
            writer.WriteNumber("peak"u8, budget.Peak);
            writer.WriteBoolean("isOver"u8, budget.IsOver);
            writer.WriteNumber("overCount"u8, budget.OverCount);
            writer.WriteBoolean("isMeasured"u8, budget.IsMeasured);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteStartArray("allocators"u8);
        var statisticsScratch = Allocator.Allocate<MemoryAllocatorStatistics>(Math.Max(AllocatorCount, 1));
        var statistics = statisticsScratch.AsSpan<MemoryAllocatorStatistics>();
        var statisticCount = GetStatistics(statistics);
        for (var i = 0; i < statisticCount; i++)
        {
            ref readonly var allocator = ref statistics[i];
            writer.WriteStartObject();
            writer.WriteNumber("id"u8, allocator.Id);
            writer.WriteString("name"u8, allocator.Name.AsUtf8());
            writer.WriteString("budget"u8, allocator.Budget.AsUtf8());
            writer.WriteNumber("allocatedBytes"u8, allocator.AllocatedBytes);
            writer.WriteNumber("peakBytes"u8, allocator.PeakBytes);
            writer.WriteNumber("capacityBytes"u8, allocator.CapacityBytes);
            writer.WriteNumber("allocations"u8, allocator.AllocationCount);
            writer.WriteNumber("frees"u8, allocator.FreeCount);
            writer.WriteNumber("live"u8, allocator.LiveCount);
            WriteMostUsedCallSites(writer, allocator.Id);
            writer.WriteEndObject();
        }

        Allocator.Free(statisticsScratch);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void GetStatistics(uint id, out MemoryAllocatorStatistics statistics)
    {
        ref var state = ref MemoryRegistryFunctions.GetAllocator(id);
        statistics = new MemoryAllocatorStatistics(
            id,
            in state.Name,
            in MemoryRegistryFunctions.GetBudget(state.Budget).Name,
            Volatile.Read(ref state.AllocatedBytes),
            Volatile.Read(ref state.PeakBytes),
            Volatile.Read(ref state.CapacityBytes),
            Volatile.Read(ref state.AllocationCount),
            Volatile.Read(ref state.FreeCount),
            Volatile.Read(ref state.LiveCount));
    }

    private static void WriteMostUsedCallSites(Utf8JsonWriter writer, uint allocatorId)
    {
        var counts = MemoryCallSiteCounts.Create();
        var total = MemoryRegistryFunctions.CountLiveBlocks(allocatorId, counts);

        if (total == 0)
        {
            counts.Destroy();
            return;
        }

        writer.WriteStartArray("liveBlocksFrom"u8);
        for (var n = 0; n < MostUsedCallSiteCount; n++)
        {
            var count = counts.TakeLargest(out var callSite);
            if (count == 0)
            {
                break;
            }

            _ = MemoryRegistryFunctions.TryFindCallSite(callSite, out var file, out var line);
            writer.WriteStartObject();
            writer.WriteString("file"u8, file.AsUtf8());
            writer.WriteNumber("line"u8, line);
            writer.WriteNumber("blocks"u8, count);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        counts.Destroy();
    }
}
