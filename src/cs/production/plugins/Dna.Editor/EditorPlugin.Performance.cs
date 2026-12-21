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

    private static MemoryBlock _frameMilliseconds;
    private static bool _isOnlyOverBudget;
    private static bool _isHidingShort;

    private static void ShowPerformance()
    {
        if (!Profiler.IsEnabled)
        {
            return;
        }

        var isOpen = Ui.BeginPanel("PERFORMANCE"u8, SectionOptions);
        Ui.Badge(CountBlocksOverBudget(), UiBadgeStatus.Warning);
        if (!isOpen)
        {
            return;
        }

        var isRecording = Profiler.IsRecording;
        if (Ui.ToggleButton(
            "Record"u8,
            ref isRecording,
            UiIcon.Record))
        {
            if (isRecording)
            {
                Profiler.Start();
            }
            else
            {
                Profiler.Stop();
            }
        }

        Ui.SameLine();
        ShowFilters();

        var timedFrameCount = Profiler.TimedFrameCount;
        if (timedFrameCount > 0)
        {
            Ui.SameLine();
            Ui.Text("{0} frames"u8, timedFrameCount);
        }

        ShowFrames();
        ShowBlocks();
        ShowJobs();
        ShowWorkers();
        Ui.EndPanel();
    }

    private static void ShowFilters()
    {
        if (!Ui.BeginPopover("Filters"u8, UiIcon.Filter))
        {
            return;
        }

        _ = Ui.Checkbox("Only over budget"u8, ref _isOnlyOverBudget);
        _ = Ui.Checkbox("Hide under 0.01 ms"u8, ref _isHidingShort);
        Ui.EndPopover();
    }

    private static bool IsFilteredOut(in ProfilerBlock block)
    {
        return (_isOnlyOverBudget && block.OverBudgetFrameCount == 0) || IsHiddenAsShort(block.SecondsPerFrame);
    }

    private static bool IsHiddenAsShort(float secondsPerFrame)
    {
        return _isHidingShort && secondsPerFrame * MillisecondsPerSecond < ShortestShownMilliseconds;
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

        var milliseconds = _frameMilliseconds.AsSpan<float>()[..seconds.Length];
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
        Ui.Text(
            "{0:F2} ms a frame, {1:F0} a second, slowest {2:F2} ms"u8,
            average,
            framesPerSecond,
            slowest);
        var blocks = Profiler.Blocks;
        var budget = blocks.IsEmpty ? 0 : blocks[0].BudgetSeconds * MillisecondsPerSecond;
        _label.Clear();
        _ = _label.AppendFormat("{0:F2} ms"u8, milliseconds[^1]);
        var plotOptions = new UiPlotOptions
        {
            Maximum = GetPlotMaximum(Math.Max(slowest, budget * PlotHeadroom)),
            Size = FramePlotSize,
            HasColumnPerValue = true,
            Overlay = _label.AsUtf8(),
            Threshold = budget,
            ThresholdLabel = budget > 0 ? "Budget"u8 : default
        };
        Ui.Plot(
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
        Ui.BeginTable();
        Ui.TableColumn("BLOCK"u8);
        Ui.TableColumnNumber("MS"u8, NumberColumnWidth);
        Ui.TableColumnNumber("FRAMES"u8, NumberColumnWidth);
        Ui.TableColumnNumber("SLOWEST"u8, NumberColumnWidth);
        Ui.TableColumnNumber("CORES"u8, NumberColumnWidth);
        Ui.TableColumnNumber("SHARE"u8, NumberColumnWidth);
        Ui.TableColumnNumber("BUDGET"u8, BudgetColumnWidth);
        Ui.TableColumnNumber("OVER"u8, NumberColumnWidth);
        Ui.TableColumnNumber("ALLOCATIONS"u8, AllocationsColumnWidth);
        Ui.TableColumnNumber("BYTES"u8, BytesColumnWidth);
        for (var i = 0; i < blocks.Length; i++)
        {
            ref readonly var block = ref blocks[i];
            if (IsFilteredOut(block))
            {
                continue;
            }

            _label.Clear();
            for (var depth = 0; depth < block.Depth; depth++)
            {
                _ = _label.Append("    "u8);
            }

            _ = _label.AppendFormat("{0}"u8, block.Name);
            Ui.TableRow();
            Ui.TableCell(_label.AsUtf8());
            ShowNumber(block.SecondsPerFrame * MillisecondsPerSecond);
            Ui.TableCell("{0}"u8, block.RanFrameCount);
            ShowNumber(block.SlowestSeconds * MillisecondsPerSecond);
            ShowCores(block.Cores);
            ShowShare(block.Share);
            ShowBudget(block);
            ShowAllocations(block.AllocationCountPerFrame, block.AllocatedBytesPerFrame);
        }

        Ui.EndTable();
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
            Ui.Text(
                "Budget {0:F2} ms: {1:F0}% given out, {2:F0}% over"u8,
                budget,
                given,
                given - PercentPerShare);
        }
        else
        {
            Ui.Text(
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
            Ui.Text(
                "Averages over the frames each block ran in, of the last {0}. Batches run on {1} threads, so CORES is at most {1}."u8,
                Profiler.AverageFrameCount,
                threadCount);
        }
        else
        {
            Ui.Text("Averages over the frames each block ran in, of the last {0}."u8, Profiler.AverageFrameCount);
        }
    }

    private static void ShowJobs()
    {
        var jobs = Profiler.Jobs;
        if (jobs.IsEmpty || !Ui.BeginPanel("JOBS"u8, SubsectionOptions))
        {
            return;
        }

        Ui.BeginTable();
        Ui.TableColumn("JOB"u8);
        Ui.TableColumnNumber("MS"u8, NumberColumnWidth);
        Ui.TableColumnNumber("BATCHES"u8, NumberColumnWidth);
        Ui.TableColumnNumber("TIMES"u8, NumberColumnWidth);
        Ui.TableColumnNumber("SLOWEST"u8, NumberColumnWidth);
        for (var i = 0; i < jobs.Length; i++)
        {
            ref readonly var job = ref jobs[i];
            if (IsHiddenAsShort(job.SecondsPerFrame))
            {
                continue;
            }

            Ui.TableRow();
            Ui.TableCell("{0}"u8, job.Name);
            ShowNumber(job.SecondsPerFrame * MillisecondsPerSecond);
            ShowNumber(job.BatchCountPerFrame);
            ShowNumber(job.CountPerFrame);
            ShowNumber(job.SlowestSeconds * MillisecondsPerSecond);
        }

        Ui.EndTable();
        Ui.EndPanel();
    }

    private static void ShowWorkers()
    {
        var workers = Profiler.Workers;
        if (workers.IsEmpty || !Ui.BeginPanel("WORKERS"u8, SubsectionOptions))
        {
            return;
        }

        Ui.BeginTable();
        Ui.TableColumn("THREAD"u8);
        Ui.TableColumnNumber("MS"u8, NumberColumnWidth);
        Ui.TableColumnNumber("BATCHES"u8, NumberColumnWidth);
        for (var i = 0; i < workers.Length; i++)
        {
            ref readonly var worker = ref workers[i];
            Ui.TableRow();
            if (i == 0)
            {
                Ui.TableCell("Game's thread"u8);
            }
            else
            {
                Ui.TableCell("Worker {0}"u8, i);
            }

            ShowNumber(worker.SecondsPerFrame * MillisecondsPerSecond);
            ShowNumber(worker.BatchCountPerFrame);
        }

        Ui.EndTable();
        Ui.EndPanel();
    }

    private static void ShowCores(float cores)
    {
        if (cores > 0)
        {
            Ui.TableCell("{0:F1}"u8, cores);
        }
        else
        {
            Ui.TableCell(default);
        }
    }

    private static void ShowShare(float share)
    {
        if (share > 0)
        {
            Ui.TableCell("{0:F1}%"u8, share * PercentPerShare);
        }
        else
        {
            Ui.TableCell(default);
        }
    }

    private static void ShowBudget(in ProfilerBlock block)
    {
        var budgetMilliseconds = block.BudgetSeconds * MillisecondsPerSecond;
        if (block.BudgetShare > 0 && budgetMilliseconds > 0)
        {
            _label.Clear();
            _ = _label.AppendFormat(
                "{0:F1}%  {1:F2} ms"u8,
                block.BudgetShare * PercentPerShare,
                budgetMilliseconds);
            Ui.TableCell(_label.AsUtf8());
        }
        else if (block.BudgetShare > 0)
        {
            ShowShare(block.BudgetShare);
        }
        else if (budgetMilliseconds > 0)
        {
            Ui.TableCell("{0:F2} ms"u8, budgetMilliseconds);
        }
        else
        {
            Ui.TableCell(default);
        }

        if (block.OverBudgetFrameCount > 0)
        {
            Ui.TableCell("{0}"u8, block.OverBudgetFrameCount);
        }
        else
        {
            Ui.TableCell(default);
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
            Ui.TableCell(default);
            Ui.TableCell(default);
        }
    }

    private static void ShowNumber(float value)
    {
        var shown = MathF.Round(value * HundredthsPerOne) / HundredthsPerOne;
        Ui.TableCell("{0:F2}"u8, shown);
    }
}
