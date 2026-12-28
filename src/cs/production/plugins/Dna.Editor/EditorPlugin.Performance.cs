// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float MillisecondsPerSecond = 1000;
    private const float PercentPerShare = 100;
    private const float HundredthsPerOne = 100;
    private const float NumberColumnWidth = 72;
    private const float AllocationsColumnWidth = 96;
    private const float BudgetColumnWidth = 128;

    private const float PlotDecadeFactor = 10;
    private const float LargestPlotDecade = 100_000;
    private const float PlotHeadroom = 1.5f;
    private const float ShortestShownMilliseconds = 0.01f;

    private static readonly Vector2 FramePlotSize = new(256, 48);

    private static void ShowPerformance()
    {
        var isRecording = Profiler.IsRecording;
        if (EditorUi.ToggleButton(
            "Record"u8,
            ref isRecording,
            UiIcon.Record))
        {
            SetProfiling(isRecording);
        }

        EditorUi.SameLine();
        ShowFilters();
        EditorUi.Badge(CountBlocksOverBudget(), EditorUiBadgeStatus.Warning);
        var timedFrameCount = Profiler.TimedFrameCount;
        if (timedFrameCount > 0)
        {
            EditorUi.SameLine();
            EditorUi.Text("{0} frames"u8, timedFrameCount);
        }

        ShowFrames();
        ShowBlocks();
        ShowJobs();
        ShowWorkers();
    }

    private static void ShowFilters()
    {
        if (!EditorUi.BeginPopover("Filters"u8, UiIcon.Filter))
        {
            return;
        }

        _ = EditorUi.Checkbox("Only over budget"u8, ref State.IsOnlyOverBudget);
        _ = EditorUi.Checkbox("Hide under 0.01 ms"u8, ref State.IsHidingShort);
        EditorUi.EndPopover();
    }

    private static bool IsFilteredOut(in ProfilerBlock block)
    {
        return (State.IsOnlyOverBudget && block.OverBudgetFrameCount == 0) || IsHiddenAsShort(block.SecondsPerFrame);
    }

    private static bool IsHiddenAsShort(float secondsPerFrame)
    {
        return State.IsHidingShort && secondsPerFrame * MillisecondsPerSecond < ShortestShownMilliseconds;
    }

    private static int CountBlocksOverBudget()
    {
        var count = 0;
        foreach (ref readonly var block in Profiler.Blocks)
        {
            count += block.OverBudgetFrameCount > 0 ? 1 : 0;
        }

        return count;
    }

    private static void ShowFrames()
    {
        var seconds = Profiler.FrameSeconds;
        if (seconds.IsEmpty)
        {
            return;
        }

        var milliseconds = State.FrameMilliseconds.AsSpan<float>()[..seconds.Length];
        var total = 0f;
        var slowest = 0f;
        for (var i = 0; i < seconds.Length; i++)
        {
            milliseconds[i] = seconds[i] * MillisecondsPerSecond;
            total += milliseconds[i];
            slowest = Math.Max(slowest, milliseconds[i]);
        }

        var average = total / seconds.Length;
        var framesPerSecond = average > 0 ? MillisecondsPerSecond / average : 0;
        EditorUi.Text(
            "{0:F2} ms a frame, {1:F0} a second, slowest {2:F2} ms"u8,
            average,
            framesPerSecond,
            slowest);
        var blocks = Profiler.Blocks;
        var budget = blocks.IsEmpty ? 0 : blocks[0].BudgetSeconds * MillisecondsPerSecond;
        State.Label.Clear();
        _ = State.Label.AppendFormat("{0:F2} ms"u8, milliseconds[^1]);
        var plotOptions = new EditorUiPlotOptions
        {
            Maximum = GetPlotMaximum(Math.Max(slowest, budget * PlotHeadroom)),
            Size = FramePlotSize,
            HasColumnPerValue = true,
            Overlay = State.Label.AsUtf8(),
            Threshold = budget,
            ThresholdLabel = budget > 0 ? "Budget"u8 : default
        };
        EditorUi.Plot(
            "Frame time"u8,
            milliseconds,
            plotOptions);
    }

    private static float GetPlotMaximum(float slowest)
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

    private static void ShowBlocks()
    {
        var blocks = Profiler.Blocks;
        if (blocks.IsEmpty)
        {
            return;
        }

        ShowFrameTimeBudget(blocks[0]);
        ShowAveraging();
        EditorUi.BeginTable();
        EditorUi.TableColumn("BLOCK"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("FRAMES"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("SLOWEST"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("CORES"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("SHARE"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("BUDGET"u8, BudgetColumnWidth);
        EditorUi.TableColumnNumber("OVER"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("ALLOCATIONS"u8, AllocationsColumnWidth);
        EditorUi.TableColumnNumber("BYTES"u8, BytesColumnWidth);
        for (var i = 0; i < blocks.Length; i++)
        {
            ref readonly var block = ref blocks[i];
            if (IsFilteredOut(block))
            {
                continue;
            }

            State.Label.Clear();
            for (var depth = 0; depth < block.Depth; depth++)
            {
                _ = State.Label.Append("    "u8);
            }

            _ = State.Label.AppendFormat("{0}"u8, block.Name);
            EditorUi.TableRow();
            EditorUi.TableCell(State.Label.AsUtf8());
            ShowNumber(block.SecondsPerFrame * MillisecondsPerSecond);
            EditorUi.TableCell("{0}"u8, block.RanFrameCount);
            ShowNumber(block.SlowestSeconds * MillisecondsPerSecond);
            ShowCores(block.Cores);
            ShowShare(block.Share);
            ShowBudget(block);
            ShowAllocations(block.AllocationCountPerFrame, block.AllocatedBytesPerFrame);
        }

        EditorUi.EndTable();
    }

    private static void ShowFrameTimeBudget(in ProfilerBlock frame)
    {
        if (frame.BudgetSeconds <= 0)
        {
            return;
        }

        var budget = frame.BudgetSeconds * MillisecondsPerSecond;
        var given = frame.GivenBudgetShare * PercentPerShare;
        if (given > PercentPerShare)
        {
            EditorUi.Text(
                "Budget {0:F2} ms: {1:F0}% given out, {2:F0}% over"u8,
                budget,
                given,
                given - PercentPerShare);
        }
        else
        {
            EditorUi.Text(
                "Budget {0:F2} ms: {1:F0}% given out, {2:F0}% left"u8,
                budget,
                given,
                PercentPerShare - given);
        }
    }

    private static void ShowAveraging()
    {
        var threadCount = Profiler.Workers.Length;
        if (threadCount > 1)
        {
            EditorUi.Text(
                "Averages over the frames each block ran in, of the last {0}. Batches run on {1} threads, so CORES is at most {1}."u8,
                Profiler.AverageFrameCount,
                threadCount);
        }
        else
        {
            EditorUi.Text("Averages over the frames each block ran in, of the last {0}."u8, Profiler.AverageFrameCount);
        }
    }

    private static void ShowJobs()
    {
        var jobs = Profiler.Jobs;
        if (jobs.IsEmpty || !EditorUi.BeginPanel("JOBS"u8, SubsectionOptions))
        {
            return;
        }

        EditorUi.BeginTable();
        EditorUi.TableColumn("JOB"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("BATCHES"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("TIMES"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("SLOWEST"u8, NumberColumnWidth);
        for (var i = 0; i < jobs.Length; i++)
        {
            ref readonly var job = ref jobs[i];
            if (IsHiddenAsShort(job.SecondsPerFrame))
            {
                continue;
            }

            EditorUi.TableRow();
            EditorUi.TableCell("{0}"u8, job.Name);
            ShowNumber(job.SecondsPerFrame * MillisecondsPerSecond);
            ShowNumber(job.BatchCountPerFrame);
            ShowNumber(job.CountPerFrame);
            ShowNumber(job.SlowestSeconds * MillisecondsPerSecond);
        }

        EditorUi.EndTable();
        EditorUi.EndPanel();
    }

    private static void ShowWorkers()
    {
        var workers = Profiler.Workers;
        if (workers.IsEmpty || !EditorUi.BeginPanel("WORKERS"u8, SubsectionOptions))
        {
            return;
        }

        EditorUi.BeginTable();
        EditorUi.TableColumn("THREAD"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberColumnWidth);
        EditorUi.TableColumnNumber("BATCHES"u8, NumberColumnWidth);
        for (var i = 0; i < workers.Length; i++)
        {
            ref readonly var worker = ref workers[i];
            EditorUi.TableRow();
            if (i == 0)
            {
                EditorUi.TableCell("Game's thread"u8);
            }
            else
            {
                EditorUi.TableCell("Worker {0}"u8, i);
            }

            ShowNumber(worker.SecondsPerFrame * MillisecondsPerSecond);
            ShowNumber(worker.BatchCountPerFrame);
        }

        EditorUi.EndTable();
        EditorUi.EndPanel();
    }

    private static void ShowCores(float cores)
    {
        if (cores > 0)
        {
            EditorUi.TableCell("{0:F1}"u8, cores);
        }
        else
        {
            EditorUi.TableCell(default);
        }
    }

    private static void ShowShare(float share)
    {
        if (share > 0)
        {
            EditorUi.TableCell("{0:F1}%"u8, share * PercentPerShare);
        }
        else
        {
            EditorUi.TableCell(default);
        }
    }

    private static void ShowBudget(in ProfilerBlock block)
    {
        var budgetMilliseconds = block.BudgetSeconds * MillisecondsPerSecond;
        if (block.BudgetShare > 0 && budgetMilliseconds > 0)
        {
            State.Label.Clear();
            _ = State.Label.AppendFormat(
                "{0:F1}%  {1:F2} ms"u8,
                block.BudgetShare * PercentPerShare,
                budgetMilliseconds);
            EditorUi.TableCell(State.Label.AsUtf8());
        }
        else if (block.BudgetShare > 0)
        {
            ShowShare(block.BudgetShare);
        }
        else if (budgetMilliseconds > 0)
        {
            EditorUi.TableCell("{0:F2} ms"u8, budgetMilliseconds);
        }
        else
        {
            EditorUi.TableCell(default);
        }

        if (block.OverBudgetFrameCount > 0)
        {
            EditorUi.TableCell("{0}"u8, block.OverBudgetFrameCount);
        }
        else
        {
            EditorUi.TableCell(default);
        }
    }

    private static void ShowAllocations(float countPerFrame, float bytesPerFrame)
    {
        if (countPerFrame > 0)
        {
            ShowNumber(countPerFrame);
            ShowBytes((long)MathF.Round(bytesPerFrame));
        }
        else
        {
            EditorUi.TableCell(default);
            EditorUi.TableCell(default);
        }
    }

    private static void ShowNumber(float value)
    {
        var shown = MathF.Round(value * HundredthsPerOne) / HundredthsPerOne;
        EditorUi.TableCell("{0:F2}"u8, shown);
    }
}
