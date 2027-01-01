// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Plugin;

internal static class StudioMetrics
{
    private const int LineCapacity = 512;
    private const int FramesPerLine = 32;
    private const int MaximumAllocatorCount = 64;
    private const float MillisecondsPerSecond = 1000;

    public static void Send()
    {
        WriteLine("\nperf begin\n"u8);
        SendHead();
        SendFrames();
        SendBlocks();
        SendJobs();
        SendWorkers();
        SendBudgets();
        SendAllocators();
        WriteLine("perf end\n"u8);
    }

    private static void SendHead()
    {
        var blocks = Profiler.Blocks;
        var budgetMilliseconds = blocks.IsEmpty ? 0 : blocks[0].BudgetSeconds * MillisecondsPerSecond;
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "perf head\t{0}\t{1}\t{2:F3}"u8,
            Profiler.IsRecording ? 1 : 0,
            Profiler.TimedFrameCount,
            budgetMilliseconds);
        _ = line.AppendFormat(
            "\t{0}\t{1}\t{2}\n"u8,
            Memory.Size,
            Memory.GivenBudgetBytes,
            Memory.IsStruggling ? 1 : 0);
        WriteLine(line.AsUtf8());
        line.Destroy();
    }

    private static void SendFrames()
    {
        var frames = Profiler.FrameSeconds;
        for (var start = 0; start < frames.Length; start += FramesPerLine)
        {
            var end = Math.Min(start + FramesPerLine, frames.Length);
            var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
            _ = line.Append("perf frames"u8);
            for (var i = start; i < end; i++)
            {
                _ = line.AppendFormat("\t{0:F2}"u8, frames[i] * MillisecondsPerSecond);
            }

            _ = line.Append("\n"u8);
            WriteLine(line.AsUtf8());
            line.Destroy();
        }
    }

    private static void SendBlocks()
    {
        var blocks = Profiler.Blocks;
        for (var i = 0; i < blocks.Length; i++)
        {
            ref readonly var block = ref blocks[i];
            var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
            _ = line.AppendFormat(
                "perf block\t{0}\t{1:F2}\t{2:F3}"u8,
                block.Depth,
                block.CountPerFrame,
                block.SecondsPerFrame * MillisecondsPerSecond);
            _ = line.AppendFormat(
                "\t{0:F3}\t{1:F2}\t{2:F0}"u8,
                block.SlowestSeconds * MillisecondsPerSecond,
                block.AllocationCountPerFrame,
                block.AllocatedBytesPerFrame);
            _ = line.AppendFormat(
                "\t{0:F3}\t{1}\t{2}\n"u8,
                block.BudgetSeconds * MillisecondsPerSecond,
                block.OverBudgetFrameCount,
                block.Name);
            WriteLine(line.AsUtf8());
            line.Destroy();
        }
    }

    private static void SendJobs()
    {
        var jobs = Profiler.Jobs;
        for (var i = 0; i < jobs.Length; i++)
        {
            ref readonly var job = ref jobs[i];
            var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
            _ = line.AppendFormat(
                "perf job\t{0:F3}\t{1:F2}\t{2:F2}"u8,
                job.SecondsPerFrame * MillisecondsPerSecond,
                job.BatchCountPerFrame,
                job.CountPerFrame);
            _ = line.AppendFormat(
                "\t{0:F3}\t{1}\n"u8,
                job.SlowestSeconds * MillisecondsPerSecond,
                job.Name);
            WriteLine(line.AsUtf8());
            line.Destroy();
        }
    }

    private static void SendWorkers()
    {
        var workers = Profiler.Workers;
        for (var i = 0; i < workers.Length; i++)
        {
            ref readonly var worker = ref workers[i];
            var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
            _ = line.AppendFormat(
                "perf worker\t{0:F3}\t{1:F2}\n"u8,
                worker.SecondsPerFrame * MillisecondsPerSecond,
                worker.BatchCountPerFrame);
            WriteLine(line.AsUtf8());
            line.Destroy();
        }
    }

    private static void SendBudgets()
    {
        var budgets = Memory.Budgets;
        for (var i = 0; i < budgets.Length; i++)
        {
            var budget = budgets[i];
            var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
            _ = line.AppendFormat(
                "perf budget\t{0}\t{1}\t{2}"u8,
                budget.Limit,
                budget.Allocated,
                budget.Peak);
            _ = line.AppendFormat(
                "\t{0}\t{1}\n"u8,
                budget.OverCount,
                budget.Name);
            WriteLine(line.AsUtf8());
            line.Destroy();
        }
    }

    private static void SendAllocators()
    {
        var block = Memory.Allocator.Allocate<MemoryAllocatorStatistics>(MaximumAllocatorCount);
        var statistics = block.AsSpan<MemoryAllocatorStatistics>();
        var count = Memory.GetStatistics(statistics);
        for (var i = 0; i < count; i++)
        {
            ref readonly var allocator = ref statistics[i];
            var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
            _ = line.AppendFormat(
                "perf alloc\t{0}\t{1}\t{2}"u8,
                allocator.Id,
                allocator.AllocatedBytes,
                allocator.PeakBytes);
            _ = line.AppendFormat(
                "\t{0}\t{1}\t{2}"u8,
                allocator.CapacityBytes,
                allocator.LiveCount,
                allocator.AllocationCount);
            _ = line.AppendFormat(
                "\t{0}\t{1}\t{2}\n"u8,
                allocator.FreeCount,
                allocator.Budget,
                allocator.Name);
            WriteLine(line.AsUtf8());
            line.Destroy();
        }

        Memory.Allocator.Free(block);
    }

    private static void WriteLine(ReadOnlySpan<byte> line)
    {
        _ = StudioConnection.Write(line);
    }
}
