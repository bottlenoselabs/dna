// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float MillisecondsPerSecond = 1000;
    private const float HundredthsPerOne = 100;
    private const int NumberDigitCount = 4;
    private const int CountDigitCount = 7;

    private const float PlotDecadeFactor = 10;
    private const float LargestPlotDecade = 100_000;

    private static readonly Vector2 FramePlotSize = new(256, 40);

    private static MemoryBlock _frameMilliseconds;

    private static void ShowPerformance()
    {
        if (!Profiler.IsEnabled || !Ui.CollapsingHeader("Performance"u8))
        {
            return;
        }

        Ui.Indent();
        var isRecording = Profiler.IsRecording;
        if (Ui.ToggleButton(
            UiIcon.Record,
            "Record"u8,
            ref isRecording))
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
        Ui.Unindent();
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
        var plotMaximum = GetPlotMaximum(slowest);
        var plotOptions = new UiPlotOptions
        {
            Maximum = plotMaximum,
            Size = FramePlotSize,
            HasColumnPerValue = true
        };
        _label.Clear();
        _ = _label.AppendFormat("0 to {0} ms##frames"u8, plotMaximum);
        Ui.PlotLines(
            _label.AsUtf8(),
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

        Ui.Text("     ms     self    times  slowest     goal     over"u8, UiTextStyle.Value);
        for (var i = 0; i < blocks.Length; i++)
        {
            ref readonly var block = ref blocks[i];
            _label.Clear();
            AppendNumber(block.SecondsPerFrame * MillisecondsPerSecond);
            AppendNumber(block.SelfSecondsPerFrame * MillisecondsPerSecond);
            AppendNumber(block.CountPerFrame);
            AppendNumber(block.SlowestSeconds * MillisecondsPerSecond);
            AppendGoal(block.GoalSeconds, block.OverGoalFrameCount);
            for (var depth = 0; depth < block.Depth; depth++)
            {
                _ = _label.Append("  "u8);
            }

            _ = _label.AppendFormat("{0}"u8, block.Name);
            Ui.Text(_label.AsUtf8(), UiTextStyle.Value);
        }
    }

    private static void ShowJobs()
    {
        var jobs = Profiler.Jobs;
        if (jobs.IsEmpty || !Ui.CollapsingHeader("Jobs"u8))
        {
            return;
        }

        Ui.Text("     ms  batches    times  slowest     goal     over"u8, UiTextStyle.Value);
        for (var i = 0; i < jobs.Length; i++)
        {
            ref readonly var job = ref jobs[i];
            _label.Clear();
            AppendNumber(job.SecondsPerFrame * MillisecondsPerSecond);
            AppendNumber(job.BatchCountPerFrame);
            AppendNumber(job.CountPerFrame);
            AppendNumber(job.SlowestSeconds * MillisecondsPerSecond);
            AppendGoal(job.GoalSeconds, job.OverGoalFrameCount);
            _ = _label.AppendFormat("{0}"u8, job.Name);
            Ui.Text(_label.AsUtf8(), UiTextStyle.Value);
        }
    }

    private static void ShowWorkers()
    {
        var workers = Profiler.Workers;
        if (workers.IsEmpty || !Ui.CollapsingHeader("Workers"u8))
        {
            return;
        }

        Ui.Text("     ms  batches"u8, UiTextStyle.Value);
        for (var i = 0; i < workers.Length; i++)
        {
            ref readonly var worker = ref workers[i];
            _label.Clear();
            AppendNumber(worker.SecondsPerFrame * MillisecondsPerSecond);
            AppendNumber(worker.BatchCountPerFrame);
            if (i == 0)
            {
                _ = _label.Append("Game's thread"u8);
            }
            else
            {
                _ = _label.AppendFormat("Worker {0}"u8, i);
            }

            Ui.Text(_label.AsUtf8(), UiTextStyle.Value);
        }
    }

    private static void AppendGoal(float goalSeconds, long overGoalFrameCount)
    {
        if (goalSeconds > 0)
        {
            AppendNumber(goalSeconds * MillisecondsPerSecond);
        }
        else
        {
            _ = _label.Append("         "u8);
        }

        if (overGoalFrameCount > 0)
        {
            AppendCount(overGoalFrameCount);
        }
        else
        {
            _ = _label.Append("         "u8);
        }
    }

    private static void AppendCount(long count)
    {
        var digitCount = 1;
        for (var limit = 10L; count >= limit && digitCount < CountDigitCount; limit *= 10)
        {
            digitCount++;
        }

        for (var i = digitCount; i < CountDigitCount; i++)
        {
            _ = _label.Append(" "u8);
        }

        _ = _label.AppendFormat("{0}  "u8, count);
    }

    private static void AppendNumber(float value)
    {
        var shown = MathF.Round(value * HundredthsPerOne) / HundredthsPerOne;
        var digitCount = 1;
        for (var limit = 10f; shown >= limit && digitCount < NumberDigitCount; limit *= 10)
        {
            digitCount++;
        }

        for (var i = digitCount; i < NumberDigitCount; i++)
        {
            _ = _label.Append(" "u8);
        }

        _ = _label.AppendFormat("{0:F2}  "u8, shown);
    }
}
