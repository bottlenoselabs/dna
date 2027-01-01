// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class PerformancePanel
{
    private const float MillisecondsPerSecond = 1000;
    private const float HundredthsPerOne = 100;
    private const float NumberColumnWidth = 72;
    private const float AllocationsColumnWidth = 96;
    private const float BudgetColumnWidth = 128;
    private const float PlotHeadroom = 1.5f;
    private const float ShortestShownMilliseconds = 0.01f;

    private static Vector2 FramePlotSize => new(256, 48);

    private static StudioUiPanelOptions SubsectionOptions => new()
    {
        IsCollapsible = true,
        IsPadded = true
    };

    public static void Show(ref GameMetrics metrics, in GameRun run)
    {
        if (!run.IsRunning)
        {
            StudioUi.Text("Start a game with Play to see its performance."u8);
            return;
        }

        var isRecording = metrics.IsRecording;
        if (StudioUi.ToggleButton(
            "Record"u8,
            ref isRecording,
            UiIcon.Record))
        {
            GameMetricsFunctions.SetRecording(
                ref metrics,
                run.Program,
                isRecording);
        }

        StudioUi.SameLine();
        ShowFilters(ref metrics);
        StudioUi.Badge(GameMetricsFunctions.CountBlocksOverBudget(metrics), StudioUiBadgeStatus.Warning);
        if (metrics.TimedFrameCount > 0)
        {
            StudioUi.SameLine();
            StudioUi.Text("{0} frames"u8, metrics.TimedFrameCount);
        }

        if (!metrics.HasData)
        {
            WaitingText.Show(run, "Waiting for frame timings..."u8);
            return;
        }

        ShowFrames(ref metrics);
        ShowBlocks(metrics);
        ShowJobs(metrics);
        ShowWorkers(metrics);
    }

    private static void ShowFilters(ref GameMetrics metrics)
    {
        if (!StudioUi.BeginPopover("Filters"u8, UiIcon.Filter))
        {
            return;
        }

        _ = StudioUi.Checkbox("Only over budget"u8, ref metrics.IsOnlyOverBudget);
        _ = StudioUi.Checkbox("Hide under 0.01 ms"u8, ref metrics.IsHidingShort);
        StudioUi.EndPopover();
    }

    private static void ShowFrames(ref GameMetrics metrics)
    {
        var milliseconds = metrics.FrameMilliseconds.AsSpan();
        if (milliseconds.IsEmpty)
        {
            return;
        }

        var total = 0f;
        var slowest = 0f;
        for (var i = 0; i < milliseconds.Length; i++)
        {
            total += milliseconds[i];
            slowest = Math.Max(slowest, milliseconds[i]);
        }

        var average = total / milliseconds.Length;
        var framesPerSecond = average > 0 ? MillisecondsPerSecond / average : 0;
        StudioUi.Text(
            "{0:F2} ms a frame, {1:F0} a second, slowest {2:F2} ms"u8,
            average,
            framesPerSecond,
            slowest);
        var budget = metrics.FrameBudgetMilliseconds;
        metrics.Label.Clear();
        _ = metrics.Label.AppendFormat("{0:F2} ms"u8, milliseconds[^1]);
        var plotOptions = new StudioUiPlotOptions
        {
            Maximum = GameMetricsFunctions.GetPlotMaximum(Math.Max(slowest, budget * PlotHeadroom)),
            Size = FramePlotSize,
            HasColumnPerValue = true,
            Overlay = metrics.Label,
            Threshold = budget,
            ThresholdLabel = budget > 0 ? "Budget"u8 : default
        };
        StudioUi.Plot(
            "Frame time"u8,
            milliseconds,
            plotOptions);
    }

    private static void ShowBlocks(in GameMetrics metrics)
    {
        var blocks = metrics.Blocks.AsSpan();
        if (blocks.IsEmpty || !StudioUi.BeginPanel("BLOCKS"u8, SubsectionOptions))
        {
            return;
        }

        if (metrics.FrameBudgetMilliseconds > 0)
        {
            StudioUi.Text("Frame budget: {0:F2} ms"u8, metrics.FrameBudgetMilliseconds);
        }

        StudioUi.BeginTable();
        StudioUi.TableColumn("BLOCK"u8);
        StudioUi.TableColumnNumber("MS"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("SLOWEST"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("CALLS"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("ALLOCS"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("BYTES"u8, AllocationsColumnWidth);
        StudioUi.TableColumnNumber("BUDGET"u8, BudgetColumnWidth);
        StudioUi.TableColumnNumber("OVER"u8, NumberColumnWidth);
        for (var i = 0; i < blocks.Length; i++)
        {
            ref readonly var block = ref blocks[i];
            if (IsFilteredOut(metrics, block))
            {
                continue;
            }

            StudioUi.TableRow();
            StudioUi.TableCell("{0}"u8, block.Name);
            ShowNumber(block.MillisecondsPerFrame);
            ShowNumber(block.SlowestMilliseconds);
            ShowNumber(block.CallsPerFrame);
            if (block.AllocationCountPerFrame > 0)
            {
                ShowNumber(block.AllocationCountPerFrame);
                ShowBytes(metrics.Label, (long)MathF.Round(block.AllocatedBytesPerFrame));
            }
            else
            {
                StudioUi.TableCell(default);
                StudioUi.TableCell(default);
            }

            if (block.BudgetMilliseconds > 0)
            {
                StudioUi.TableCell("{0:F2} ms"u8, block.BudgetMilliseconds);
            }
            else
            {
                StudioUi.TableCell(default);
            }

            if (block.OverBudgetFrameCount > 0)
            {
                StudioUi.TableCell("{0}"u8, block.OverBudgetFrameCount);
            }
            else
            {
                StudioUi.TableCell(default);
            }
        }

        StudioUi.EndTable();
        StudioUi.EndPanel();
    }

    private static void ShowJobs(in GameMetrics metrics)
    {
        var jobs = metrics.Jobs.AsSpan();
        if (jobs.IsEmpty || !StudioUi.BeginPanel("JOBS"u8, SubsectionOptions))
        {
            return;
        }

        StudioUi.BeginTable();
        StudioUi.TableColumn("JOB"u8);
        StudioUi.TableColumnNumber("MS"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("BATCHES"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("TIMES"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("SLOWEST"u8, NumberColumnWidth);
        for (var i = 0; i < jobs.Length; i++)
        {
            ref readonly var job = ref jobs[i];
            if (metrics.IsHidingShort && job.MillisecondsPerFrame < ShortestShownMilliseconds)
            {
                continue;
            }

            StudioUi.TableRow();
            StudioUi.TableCell("{0}"u8, job.Name);
            ShowNumber(job.MillisecondsPerFrame);
            ShowNumber(job.BatchesPerFrame);
            ShowNumber(job.CallsPerFrame);
            ShowNumber(job.SlowestMilliseconds);
        }

        StudioUi.EndTable();
        StudioUi.EndPanel();
    }

    private static void ShowWorkers(in GameMetrics metrics)
    {
        var workers = metrics.Workers.AsSpan();
        if (workers.IsEmpty || !StudioUi.BeginPanel("WORKERS"u8, SubsectionOptions))
        {
            return;
        }

        StudioUi.BeginTable();
        StudioUi.TableColumn("THREAD"u8);
        StudioUi.TableColumnNumber("MS"u8, NumberColumnWidth);
        StudioUi.TableColumnNumber("BATCHES"u8, NumberColumnWidth);
        for (var i = 0; i < workers.Length; i++)
        {
            ref readonly var worker = ref workers[i];
            StudioUi.TableRow();
            if (i == 0)
            {
                StudioUi.TableCell("Game's thread"u8);
            }
            else
            {
                StudioUi.TableCell("Worker {0}"u8, i);
            }

            ShowNumber(worker.MillisecondsPerFrame);
            ShowNumber(worker.BatchesPerFrame);
        }

        StudioUi.EndTable();
        StudioUi.EndPanel();
    }

    private static bool IsFilteredOut(in GameMetrics metrics, in GameMetricsBlock block)
    {
        return (metrics.IsOnlyOverBudget && block.OverBudgetFrameCount == 0)
            || (metrics.IsHidingShort && block.MillisecondsPerFrame < ShortestShownMilliseconds);
    }

    private static void ShowNumber(float value)
    {
        var shown = MathF.Round(value * HundredthsPerOne) / HundredthsPerOne;
        StudioUi.TableCell("{0:F2}"u8, shown);
    }

    private static void ShowBytes(StringBounded label, long bytes)
    {
        label.Clear();
        GameMetricsFunctions.AppendBytes(label, bytes);
        StudioUi.TableCell(label);
    }
}
