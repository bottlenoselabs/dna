// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameMetricsFunctions
{
    public const long Kilobyte = 1024;
    public const long Megabyte = 1024 * Kilobyte;
    public const long Gigabyte = 1024 * Megabyte;

    private const float PlotDecadeFactor = 10;
    private const float LargestPlotDecade = 100_000;

    private static ReadOnlySpan<byte> RequestLine => "perf\n"u8;

    private static ReadOnlySpan<byte> RecordOnLine => "perf on\n"u8;

    private static ReadOnlySpan<byte> RecordOffLine => "perf off\n"u8;

    private static ReadOnlySpan<byte> BeginLine => "perf begin"u8;

    private static ReadOnlySpan<byte> EndLine => "perf end"u8;

    private static ReadOnlySpan<byte> HeadPrefix => "perf head\t"u8;

    private static ReadOnlySpan<byte> FramesPrefix => "perf frames\t"u8;

    private static ReadOnlySpan<byte> BlockPrefix => "perf block\t"u8;

    private static ReadOnlySpan<byte> JobPrefix => "perf job\t"u8;

    private static ReadOnlySpan<byte> WorkerPrefix => "perf worker\t"u8;

    private static ReadOnlySpan<byte> BudgetPrefix => "perf budget\t"u8;

    private static ReadOnlySpan<byte> AllocatorPrefix => "perf alloc\t"u8;

    public static void Reset(ref GameMetrics metrics)
    {
        metrics.FrameMilliseconds.Clear();
        metrics.MemoryMegabytes.Clear();
        metrics.Blocks.Clear();
        metrics.Jobs.Clear();
        metrics.Workers.Clear();
        metrics.Budgets.Clear();
        metrics.Allocators.Clear();
        metrics.TimedFrameCount = 0;
        metrics.FrameBudgetMilliseconds = 0;
        metrics.MemorySize = 0;
        metrics.MemoryGivenBytes = 0;
        metrics.IsRecording = false;
        metrics.IsMemoryStruggling = false;
        metrics.IsWaiting = false;
        metrics.IsReading = false;
        metrics.HasData = false;
        metrics.NextRequestTime = default;
    }

    public static void Update(
        ref GameMetrics metrics,
        in ChildProgram program,
        bool isRunning,
        bool isPanelVisible,
        LocalTime now)
    {
        if (!isRunning || !isPanelVisible || metrics.IsWaiting || now < metrics.NextRequestTime)
        {
            return;
        }

        if (!program.WriteInput(RequestLine).IsError)
        {
            metrics.IsWaiting = true;
            metrics.NextRequestTime = now + TimeSpan.FromTicks(GameMetrics.PollTicks);
        }
    }

    public static void SetRecording(
        ref GameMetrics metrics,
        in ChildProgram program,
        bool isRecording)
    {
        if (!program.WriteInput(isRecording ? RecordOnLine : RecordOffLine).IsError)
        {
            metrics.IsRecording = isRecording;
            metrics.IsWaiting = true;
        }
    }

    public static bool TryReadLine(ref GameMetrics metrics, StringSpan line)
    {
        var utf8 = line.AsUtf8();
        if (utf8.SequenceEqual(BeginLine))
        {
            BeginSnapshot(ref metrics);
            return true;
        }

        if (utf8.SequenceEqual(EndLine))
        {
            EndSnapshot(ref metrics);
            return true;
        }

        if (utf8.StartsWith(HeadPrefix))
        {
            ReadHead(ref metrics, utf8[HeadPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(FramesPrefix))
        {
            ReadFrames(ref metrics, utf8[FramesPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(BlockPrefix))
        {
            ReadBlock(ref metrics, utf8[BlockPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(JobPrefix))
        {
            ReadJob(ref metrics, utf8[JobPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(WorkerPrefix))
        {
            ReadWorker(ref metrics, utf8[WorkerPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(BudgetPrefix))
        {
            ReadBudget(ref metrics, utf8[BudgetPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(AllocatorPrefix))
        {
            ReadAllocator(ref metrics, utf8[AllocatorPrefix.Length..]);
            return true;
        }

        return false;
    }

    public static int CountBlocksOverBudget(in GameMetrics metrics)
    {
        var count = 0;
        var blocks = metrics.Blocks.AsSpan();
        for (var i = 0; i < blocks.Length; i++)
        {
            count += blocks[i].OverBudgetFrameCount > 0 ? 1 : 0;
        }

        return count;
    }

    public static float GetPlotMaximum(float slowest)
    {
        ReadOnlySpan<float> steps = [1, 2, 5];
        for (var decade = 1f; decade < LargestPlotDecade; decade *= PlotDecadeFactor)
        {
            foreach (var step in steps)
            {
                if (step * decade >= slowest)
                {
                    return step * decade;
                }
            }
        }

        return LargestPlotDecade;
    }

    public static void AppendBytes(StringBounded destination, long bytes)
    {
        if (bytes >= Gigabyte)
        {
            _ = destination.AppendFormat("{0:F1} GB"u8, (double)bytes / Gigabyte);
        }
        else if (bytes >= Megabyte)
        {
            _ = destination.AppendFormat("{0:F1} MB"u8, (double)bytes / Megabyte);
        }
        else if (bytes >= Kilobyte)
        {
            _ = destination.AppendFormat("{0:F1} KB"u8, (double)bytes / Kilobyte);
        }
        else
        {
            _ = destination.AppendFormat("{0} B"u8, bytes);
        }
    }

    private static void BeginSnapshot(ref GameMetrics metrics)
    {
        metrics.FrameMilliseconds.Clear();
        metrics.Blocks.Clear();
        metrics.Jobs.Clear();
        metrics.Workers.Clear();
        metrics.Budgets.Clear();
        metrics.Allocators.Clear();
        metrics.IsReading = true;
    }

    private static void EndSnapshot(ref GameMetrics metrics)
    {
        metrics.IsReading = false;
        metrics.IsWaiting = false;
        metrics.HasData = true;
        if (metrics.MemorySize <= 0)
        {
            return;
        }

        var allocated = 0L;
        var budgets = metrics.Budgets.AsSpan();
        for (var i = 0; i < budgets.Length; i++)
        {
            allocated += budgets[i].Allocated;
        }

        var history = metrics.MemoryMegabytes.AsSpan();
        if (metrics.MemoryMegabytes.Count == GameMetrics.MaximumMemoryHistoryCount)
        {
            history[1..].CopyTo(history);
            history[^1] = (float)allocated / Megabyte;
        }
        else
        {
            _ = metrics.MemoryMegabytes.Add((float)allocated / Megabyte);
        }
    }

    private static void ReadHead(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        if (TryReadLong(TakeField(ref fields), out var isRecording))
        {
            metrics.IsRecording = isRecording != 0;
        }

        if (TryReadLong(TakeField(ref fields), out var timedFrames))
        {
            metrics.TimedFrameCount = timedFrames;
        }

        if (Strings.ReadFloat(TakeField(ref fields), out var budgetMs))
        {
            metrics.FrameBudgetMilliseconds = budgetMs;
        }

        if (TryReadLong(TakeField(ref fields), out var memorySize))
        {
            metrics.MemorySize = memorySize;
        }

        if (TryReadLong(TakeField(ref fields), out var givenBytes))
        {
            metrics.MemoryGivenBytes = givenBytes;
        }

        if (TryReadLong(TakeField(ref fields), out var struggling))
        {
            metrics.IsMemoryStruggling = struggling != 0;
        }
    }

    private static void ReadFrames(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        while (!fields.IsEmpty && metrics.FrameMilliseconds.Count < GameMetrics.MaximumFrameCount)
        {
            var token = TakeField(ref fields);
            if (Strings.ReadFloat(token, out var ms))
            {
                _ = metrics.FrameMilliseconds.Add(ms);
            }
        }
    }

    private static void ReadBlock(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        if (metrics.Blocks.Count >= GameMetrics.MaximumBlockCount)
        {
            return;
        }

        _ = metrics.Blocks.Add(default);
        ref var block = ref metrics.Blocks[metrics.Blocks.Count - 1];
        if (TryReadLong(TakeField(ref fields), out var depth))
        {
            block.Depth = (int)depth;
        }

        _ = Strings.ReadFloat(TakeField(ref fields), out block.CallsPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out block.MillisecondsPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out block.SlowestMilliseconds);
        _ = Strings.ReadFloat(TakeField(ref fields), out block.AllocationCountPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out block.AllocatedBytesPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out block.BudgetMilliseconds);
        _ = TryReadLong(TakeField(ref fields), out block.OverBudgetFrameCount);
        SetInline(ref block.Name, fields);
    }

    private static void ReadJob(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        if (metrics.Jobs.Count >= GameMetrics.MaximumJobCount)
        {
            return;
        }

        _ = metrics.Jobs.Add(default);
        ref var job = ref metrics.Jobs[metrics.Jobs.Count - 1];
        _ = Strings.ReadFloat(TakeField(ref fields), out job.MillisecondsPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out job.BatchesPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out job.CallsPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out job.SlowestMilliseconds);
        SetInline(ref job.Name, fields);
    }

    private static void ReadWorker(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        if (metrics.Workers.Count >= GameMetrics.MaximumWorkerCount)
        {
            return;
        }

        _ = metrics.Workers.Add(default);
        ref var worker = ref metrics.Workers[metrics.Workers.Count - 1];
        _ = Strings.ReadFloat(TakeField(ref fields), out worker.MillisecondsPerFrame);
        _ = Strings.ReadFloat(TakeField(ref fields), out worker.BatchesPerFrame);
    }

    private static void ReadBudget(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        if (metrics.Budgets.Count >= GameMetrics.MaximumBudgetCount)
        {
            return;
        }

        _ = metrics.Budgets.Add(default);
        ref var budget = ref metrics.Budgets[metrics.Budgets.Count - 1];
        _ = TryReadLong(TakeField(ref fields), out budget.Limit);
        _ = TryReadLong(TakeField(ref fields), out budget.Allocated);
        _ = TryReadLong(TakeField(ref fields), out budget.Peak);
        _ = TryReadLong(TakeField(ref fields), out budget.OverCount);
        SetInline(ref budget.Name, fields);
    }

    private static void ReadAllocator(ref GameMetrics metrics, ReadOnlySpan<byte> fields)
    {
        if (metrics.Allocators.Count >= GameMetrics.MaximumAllocatorCount)
        {
            return;
        }

        _ = metrics.Allocators.Add(default);
        ref var allocator = ref metrics.Allocators[metrics.Allocators.Count - 1];
        if (TryReadLong(TakeField(ref fields), out var id))
        {
            allocator.Id = (uint)id;
        }

        _ = TryReadLong(TakeField(ref fields), out allocator.Allocated);
        _ = TryReadLong(TakeField(ref fields), out allocator.Peak);
        _ = TryReadLong(TakeField(ref fields), out allocator.Capacity);
        _ = TryReadLong(TakeField(ref fields), out allocator.Live);
        _ = TryReadLong(TakeField(ref fields), out allocator.Allocations);
        _ = TryReadLong(TakeField(ref fields), out allocator.Frees);
        SetInline(ref allocator.Budget, TakeField(ref fields));
        SetInline(ref allocator.Name, fields);
    }

    private static void SetInline(ref StringInline target, ReadOnlySpan<byte> value)
    {
        var length = Utf8.FindCharacterStart(value, StringInline.MaximumLength);
        target = new StringInline(value[..length]);
    }

    private static ReadOnlySpan<byte> TakeField(scoped ref ReadOnlySpan<byte> fields)
    {
        var index = fields.IndexOf((byte)'\t');
        var field = index < 0 ? fields : fields[..index];
        fields = index < 0 ? default : fields[(index + 1)..];
        return field;
    }

    private static bool TryReadLong(ReadOnlySpan<byte> text, out long value)
    {
        return Utf8.ReadInteger(text, out value) == text.Length && !text.IsEmpty;
    }
}
