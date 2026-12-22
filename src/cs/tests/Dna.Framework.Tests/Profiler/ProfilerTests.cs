// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerTests : IDisposable
{
    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(2);
    private static readonly TimeSpan SpinMargin = TimeSpan.FromMilliseconds(0.1);

    public ProfilerTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        Profiler.Stop();
        Profiler.MarkFrame();
        LogMessages.Release();
    }

    [Fact]
    public void TheBuildFilesSpellTheSwitchAsTheProfilerDoes()
    {
        var targets = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ZeroCSharp.targets"));
        var isInTheGamesSettings = AppContext.TryGetSwitch(Profiler.IsEnabledSwitch, out var isEnabled);

        Assert.True(isInTheGamesSettings);
        Assert.True(isEnabled);
        Assert.True(Profiler.IsEnabled);
        Assert.Contains($"_DnaZeroFeature Include=\"{Profiler.IsEnabledSwitch}=$(IsEnabledProfiler)\"", targets, StringComparison.Ordinal);
    }

    [Fact]
    public void NothingIsTimedUntilTheProfilerIsStarted()
    {
        var frameCountBefore = Profiler.FrameSeconds.Length;
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Not started"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.False(Profiler.IsRecording);
        Assert.Equal(frameCountBefore, Profiler.FrameSeconds.Length);
        Assert.DoesNotContain(ListBlocks(), static line => line.Contains("Not started", StringComparison.Ordinal));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void StartingAndStoppingTakeEffectAtTheNextFrame()
    {
        Profiler.Start();
        var isRecordingBeforeTheFrame = Profiler.IsRecording;
        Profiler.MarkFrame();
        var isRecordingInTheFrame = Profiler.IsRecording;
        Profiler.Stop();
        var isRecordingAfterStop = Profiler.IsRecording;
        Profiler.MarkFrame();

        Assert.False(isRecordingBeforeTheFrame);
        Assert.True(isRecordingInTheFrame);
        Assert.True(isRecordingAfterStop);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void BlocksAreListedAsTheyNestWithHowOftenTheyRanInAFrame()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.Begin("Plants"u8);
            Profiler.End();
            Profiler.End();
            Profiler.Begin("Draw"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame x1", "  Step x1", "    Air x2", "    Plants x1", "  Draw x1"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void BlocksAreListedOnlyOnceThirtyFramesAreAveraged()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount - 1; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        var countBefore = Profiler.Blocks.Length;
        Profiler.MarkFrame();

        Assert.Equal(0, countBefore);
        Assert.Equal(["Frame x1", "  Step x1 in 29"], ListBlocks());
    }

    [Fact]
    public void ABlocksNumbersAreAveragesOverTheFramesItRanIn()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            if (frame % 2 == 0)
            {
                Profiler.Begin("Day"u8);
                Spin();
                Profiler.End();
            }

            Profiler.End();
            Profiler.MarkFrame();
        }

        var blocks = Profiler.Blocks;
        var frameBlock = blocks[0];
        var step = blocks[1];
        var day = blocks[2];
        Assert.Equal(Profiler.AverageFrameCount, frameBlock.RanFrameCount);
        Assert.Equal(Profiler.AverageFrameCount, step.RanFrameCount);
        Assert.Equal(Profiler.AverageFrameCount / 2, day.RanFrameCount);
        Assert.Equal(1, day.CountPerFrame);
        Assert.True(day.SecondsPerFrame >= SpinTime.TotalSeconds, $"Day took {day.SecondsPerFrame} s");
        Assert.True(step.SecondsPerFrame < day.SecondsPerFrame, $"Step took {step.SecondsPerFrame} s, and Day {day.SecondsPerFrame} s");
    }

    [Fact]
    public void ABlockIsListedUntilItHasntRunFor240Frames()
    {
        Start();
        Profiler.Begin("Load"u8);
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount);
        var first = ListBlocks();
        MarkFrames(Profiler.MaximumFrameCount - Profiler.AverageFrameCount);
        var last = ListBlocks();
        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(["Frame x1", "  Load x1 in 1"], first);
        Assert.Equal(["Frame x1", "  Load x0 in 0"], last);
        Assert.Equal(["Frame x1"], ListBlocks());
    }

    [Fact]
    public void ABlockKeepsTheMostItTookInOneFrameFor240Frames()
    {
        Start();
        Profiler.Begin("Day"u8);
        Spin();
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount);
        var first = Profiler.Blocks[1];
        var slowestFrameOfFirst = Profiler.Blocks[0].SlowestSeconds;
        Profiler.Begin("Day"u8);
        Profiler.End();
        MarkFrames(Profiler.MaximumFrameCount - Profiler.AverageFrameCount);
        var last = Profiler.Blocks[1];
        MarkFrames(Profiler.AverageFrameCount);
        var afterwards = Profiler.Blocks[1];

        Assert.True(first.SlowestSeconds >= SpinTime.TotalSeconds, $"Day took {first.SlowestSeconds} s at most");
        Assert.Equal(first.SlowestSeconds, first.SecondsPerFrame, 0.0001f);
        Assert.True(slowestFrameOfFirst >= first.SlowestSeconds);
        Assert.Equal(first.SlowestSeconds, last.SlowestSeconds);
        Assert.Equal(0, last.SecondsPerFrame);
        Assert.True(afterwards.SlowestSeconds < SpinTime.TotalSeconds / 2, $"Day took {afterwards.SlowestSeconds} s at most afterwards");
    }

    [Fact]
    public void TheSameNameInAnotherBlockIsAnotherBlock()
    {
        Start();
        Profiler.Begin("Step"u8);
        Profiler.Begin("Wait"u8);
        Profiler.End();
        Profiler.End();
        Profiler.Begin("Draw"u8);
        Profiler.Begin("Wait"u8);
        Profiler.End();
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(["Frame x1", "  Step x1 in 1", "    Wait x1 in 1", "  Draw x1 in 1", "    Wait x1 in 1"], ListBlocks());
    }

    [Fact]
    public void ANameLongerThanThirtyOneBytesIsCutAndStaysOneBlock()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("A name that is longer than thirty-one bytes"u8);
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(["Frame x1", "  A name that is longer than thir x1"], ListBlocks());
    }

    [Fact]
    public void BlocksNestedDeeperThanTheProfilerGoesAreTimedInTheOneTheyAreIn()
    {
        Start();
        for (var depth = 0; depth < Profiler.MaximumDepth + 8; depth++)
        {
            Profiler.Begin("Deeper"u8);
        }

        for (var depth = 0; depth < Profiler.MaximumDepth + 8; depth++)
        {
            Profiler.End();
        }

        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(1 + Profiler.MaximumDepth, Profiler.Blocks.Length);
        Assert.Equal(Profiler.MaximumDepth, Profiler.Blocks[^1].Depth);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void BlocksPastTheProfilersRoomArentTimedAndItWarnsOnce()
    {
        Start();
        for (var number = 0; number < Profiler.MaximumBlockCount + 40; number++)
        {
            Profiler.Begin(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"Block {number}")));
            Profiler.End();
        }

        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(Profiler.MaximumBlockCount, Profiler.Blocks.Length);
        Assert.Contains("256 blocks", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void EndingABlockThatWasntBegunIsAProblem()
    {
        Start();

        Profiler.End();

        Assert.Contains("wasn't begun", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void ABlockLeftOpenWhenItsFrameEndsIsAProblemAndTheNextFrameStartsClean()
    {
        Start();
        Profiler.Begin("Open"u8);
        Profiler.MarkFrame();
        var messagesAfterTheFrame = LogMessages.Messages.ToArray();
        Profiler.Begin("Step"u8);
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount - 1);

        Assert.Contains("not ended", Assert.Single(messagesAfterTheFrame), StringComparison.Ordinal);
        Assert.Single(LogMessages.Messages);
        Assert.Equal(["Frame x1", "  Step x1 in 1"], ListBlocks());
    }

    [Fact]
    public void TheFramesTimesAreKeptOldestFirstUpToTheLast240()
    {
        Start();
        MarkFrames(2);
        Spin();
        MarkFrames(3);
        var third = Profiler.FrameSeconds[2];
        var countAfterFive = Profiler.FrameSeconds.Length;
        MarkFrames(Profiler.MaximumFrameCount - 1);
        Spin();
        MarkFrames(1);
        var frames = Profiler.FrameSeconds;

        Assert.Equal(5, countAfterFive);
        Assert.True(third >= SpinTime.TotalSeconds, $"The third frame took {third} s");
        Assert.Equal(Profiler.MaximumFrameCount, frames.Length);
        Assert.True(frames[^1] >= SpinTime.TotalSeconds, $"The newest frame took {frames[^1]} s");
        Assert.True(frames[2] < SpinTime.TotalSeconds / 2, $"The third frame that's kept took {frames[2]} s");
    }

    [Fact]
    public void BlocksOfAnotherThreadArentTimed()
    {
        Start();
        var other = new System.Threading.Thread(static () =>
        {
            Profiler.Begin("Other"u8);
            Profiler.End();
            Profiler.End();
        });
        other.Start();
        other.Join();
        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(["Frame x1"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void StartingAgainForgetsWhatWasTimedBefore()
    {
        Start();
        Profiler.Begin("Before"u8);
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount);
        Profiler.Stop();
        Profiler.MarkFrame();
        var countWhileStopped = Profiler.Blocks.Length;

        Start();

        Assert.Equal(2, countWhileStopped);
        Assert.True(Profiler.Blocks.IsEmpty);
        Assert.True(Profiler.FrameSeconds.IsEmpty);
    }

    [Fact]
    public void TimingBlocksMakesNoGarbage()
    {
        Start();
        MarkFrames(Profiler.AverageFrameCount);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 4 * Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8);
            Profiler.End();
            Profiler.End();
            Profiler.MarkFrame();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void AWorldsPhasesAndSystemsAreTimed()
    {
        var world = World.Create("Systems"u8);
        world.Set(default(TestRecord));
        world.AddSystem(new RecordingSystem { Number = 1 });
        world.AddSystem(new RecordingSystem { Number = 2 });
        world.AddSystem(new RecordingSystem { Number = 3 }, SystemPhase.OnStore);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            Profiler.MarkFrame();
        }

        var blocks = ListBlocks();
        world.Destroy();

        Assert.Equal(["Frame x1", "  Systems x1", "    OnUpdate x1", "      RecordingSystem x2", "    OnStore x1", "      RecordingSystem x1"], blocks);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ASystemThatDidNotRunIsNotTimed()
    {
        var world = World.Create("Systems"u8);
        world.Set(default(TestRecord));
        world.AddSystem(new RecordingSystem { Number = 1 });
        world.AddSystem(default(YearlySystem), SystemPhase.OnStore);
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            Profiler.MarkFrame();
        }

        var blocks = ListBlocks();
        world.Destroy();

        Assert.Equal(["Frame x1", "  Systems x1", "    OnUpdate x1", "      RecordingSystem x1"], blocks);
    }

    private static void Start()
    {
        Profiler.Start();
        Profiler.MarkFrame();
    }

    private static void MarkFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            Profiler.MarkFrame();
        }
    }

    private static void Spin()
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < SpinTime + SpinMargin)
        {
            System.Threading.Thread.SpinWait(16);
        }
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            var name = blocks[i].Name;
            var indent = new string(' ', blocks[i].Depth * 2);
            var text = Encoding.UTF8.GetString(name.AsUtf8());
            var ranFrames = blocks[i].RanFrameCount < Profiler.AverageFrameCount ? string.Create(CultureInfo.InvariantCulture, $" in {blocks[i].RanFrameCount}") : string.Empty;
            lines[i] = string.Create(CultureInfo.InvariantCulture, $"{indent}{text} x{blocks[i].CountPerFrame}{ranFrames}");
        }

        return lines;
    }
}
