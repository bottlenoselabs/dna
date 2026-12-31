// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class ProfilerTests : IDisposable
{
    private static readonly TimeSpan SlowTime = TimeSpan.FromMinutes(30);

    public ProfilerTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        ProfiledFrames.Stop();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAProfilerThatIsNotStarted_WhenABlockRuns_ThenItIsNotTimed()
    {
        var frameCountBefore = Profiler.FrameSeconds.Length;

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Not started"u8);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.False(Profiler.IsRecording);
        Assert.Equal(frameCountBefore, Profiler.FrameSeconds.Length);
        Assert.All(ListBlocks(), static line => Assert.DoesNotContain("Not started", line, StringComparison.Ordinal));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenTheProfilerIsStartedAndStopped_ThenEachTakesEffectAtTheNextFrame()
    {
        Profiler.Start();
        var isRecordingBeforeTheFrame = Profiler.IsRecording;
        ProfiledFrames.MarkNext();
        var isRecordingInTheFrame = Profiler.IsRecording;
        Profiler.Stop();
        var isRecordingAfterStop = Profiler.IsRecording;
        ProfiledFrames.MarkNext();

        Assert.False(isRecordingBeforeTheFrame);
        Assert.True(isRecordingInTheFrame);
        Assert.True(isRecordingAfterStop);
        Assert.False(Profiler.IsRecording);
    }

    [Fact]
    public void WhenBlocksRun_ThenTheyAreListedAsTheyNestWithHowOftenTheyRanInAFrame()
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
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame x1", "  Step x1", "    Air x2", "    Plants x1", "  Draw x1"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTwentyNineFrames_WhenTheThirtiethEnds_ThenTheBlocksAreListed()
    {
        Start();
        for (var frame = 0; frame < Profiler.AverageFrameCount - 1; frame++)
        {
            Profiler.Begin("Step"u8);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        var countBefore = Profiler.Blocks.Length;
        ProfiledFrames.MarkNext();

        Assert.Equal(0, countBefore);
        Assert.Equal(["Frame x1", "  Step x1 in 29"], ListBlocks());
    }

    [Fact]
    public void WhenABlockRunsInSomeFrames_ThenItsNumbersAreAveragesOverThoseFrames()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            if (frame % 2 == 0)
            {
                Profiler.Begin("Day"u8);
                ProfilerClock.Advance(SlowTime);
                Profiler.End();
            }

            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        var blocks = Profiler.Blocks;
        var frameBlock = blocks[0];
        var step = blocks[1];
        var day = blocks[2];
        Assert.Equal(Profiler.AverageFrameCount, frameBlock.RanFrameCount);
        Assert.Equal(Profiler.AverageFrameCount, step.RanFrameCount);
        Assert.Equal(Profiler.AverageFrameCount / 2, day.RanFrameCount);
        Assert.Equal(1, day.CountPerFrame);
        Assert.True(day.SecondsPerFrame >= SlowTime.TotalSeconds, $"Day took {day.SecondsPerFrame} s");
        Assert.True(step.SecondsPerFrame < day.SecondsPerFrame, $"Step took {step.SecondsPerFrame} s, and Day {day.SecondsPerFrame} s");
    }

    [Fact]
    public void GivenABlockThatRanOnce_WhenFramesPass_ThenItIsListedFor240Frames()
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
    public void GivenABlockThatWasSlowOnce_WhenFramesPass_ThenItKeepsTheMostItTookFor240Frames()
    {
        Start();
        Profiler.Begin("Day"u8);
        ProfilerClock.Advance(SlowTime);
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

        Assert.True(first.SlowestSeconds >= SlowTime.TotalSeconds, $"Day took {first.SlowestSeconds} s at most");
        Assert.Equal(first.SlowestSeconds, first.SecondsPerFrame, 0.0001f);
        Assert.True(slowestFrameOfFirst >= first.SlowestSeconds);
        Assert.Equal(first.SlowestSeconds, last.SlowestSeconds);
        Assert.Equal(0, last.SecondsPerFrame);
        Assert.True(afterwards.SlowestSeconds < SlowTime.TotalSeconds / 2, $"Day took {afterwards.SlowestSeconds} s at most afterwards");
    }

    [Fact]
    public void WhenTheSameNameIsBegunInAnotherBlock_ThenItIsAnotherBlock()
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
    public void WhenABlocksNameIsLongerThanThirtyOneBytes_ThenItIsCutAndStaysOneBlock()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("A name that is longer than thirty-one bytes"u8);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame x1", "  A name that is longer than thir x1"], ListBlocks());
    }

    [Fact]
    public void GivenACharacterThatIsNotWholeInThirtyOneBytes_WhenABlocksNameIsCut_ThenTheCharacterIsLeftOut()
    {
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("A name that is longer than thié"u8);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame x1", "  A name that is longer than thi x1"], ListBlocks());
    }

    [Fact]
    public void WhenBlocksNestDeeperThanTheProfilerGoes_ThenTheyAreTimedInTheOneTheyAreIn()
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
    public void WhenMoreBlocksRunThanTheProfilerHasRoomFor_ThenTheRestAreNotTimedAndItWarnsOnce()
    {
        Start();

        for (var number = 0; number < Profiler.MaximumBlockCount + 40; number++)
        {
            var name = new StringInline("Block "u8);
            Assert.True(name.Append(number));
            Profiler.Begin(name);
            Profiler.End();
        }

        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(Profiler.MaximumBlockCount, Profiler.Blocks.Length);
        Assert.Contains("256 blocks", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenABlockThatWasNotBegunIsEnded_ThenItIsAProblem()
    {
        Start();

        Profiler.End();

        Assert.Contains("wasn't begun", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAFrameEndsWithABlockLeftOpen_ThenItIsAProblemAndTheNextFrameStartsClean()
    {
        Start();

        Profiler.Begin("Open"u8);
        ProfiledFrames.MarkNext();
        var messagesAfterTheFrame = LogMessages.Messages;
        Profiler.Begin("Step"u8);
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount - 1);

        Assert.Contains("not ended", Assert.Single(messagesAfterTheFrame), StringComparison.Ordinal);
        Assert.Single(LogMessages.Messages);
        Assert.Equal(["Frame x1", "  Step x1 in 1"], ListBlocks());
    }

    [Fact]
    public void WhenFramesEnd_ThenTheLast240TimesAreKeptOldestFirst()
    {
        Start();

        MarkFrames(2);
        ProfilerClock.Advance(SlowTime);
        MarkFrames(3);
        var third = Profiler.FrameSeconds[2];
        var countAfterFive = Profiler.FrameSeconds.Length;
        MarkFrames(Profiler.MaximumFrameCount - 1);
        ProfilerClock.Advance(SlowTime);
        MarkFrames(1);
        var frames = Profiler.FrameSeconds;

        Assert.Equal(5, countAfterFive);
        Assert.True(third >= SlowTime.TotalSeconds, $"The third frame took {third} s");
        Assert.Equal(Profiler.MaximumFrameCount, frames.Length);
        Assert.True(frames[^1] >= SlowTime.TotalSeconds, $"The newest frame took {frames[^1]} s");
        Assert.True(frames[2] < SlowTime.TotalSeconds / 2, $"The third frame that's kept took {frames[2]} s");
    }

    [Fact]
    public void WhenABlockRunsOnAnotherThread_ThenItIsNotTimed()
    {
        Start();

        var threads = TestThreads.Start(1, static _ =>
        {
            Profiler.Begin("Other"u8);
            Profiler.End();
            Profiler.End();
        });
        TestThreads.Join(threads);
        MarkFrames(Profiler.AverageFrameCount);

        Assert.Equal(["Frame x1"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenABlockThatWasTimed_WhenTheProfilerStartsAgain_ThenItForgetsWhatWasTimed()
    {
        Start();
        Profiler.Begin("Before"u8);
        Profiler.End();
        MarkFrames(Profiler.AverageFrameCount);
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        var countWhileStopped = Profiler.Blocks.Length;

        Start();

        Assert.Equal(2, countWhileStopped);
        Assert.True(Profiler.Blocks.IsEmpty);
        Assert.True(Profiler.FrameSeconds.IsEmpty);
    }

    [Fact]
    public void GivenAStartedProfiler_WhenBlocksAreTimed_ThenNoGarbageIsMade()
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
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static void MarkFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            ProfiledFrames.MarkNext();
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
            var text = Utf8Strings.ToString(name);
            var ranFrames = blocks[i].RanFrameCount < Profiler.AverageFrameCount ? " in " + Utf8Strings.ToString(blocks[i].RanFrameCount) : string.Empty;
            lines[i] = indent + text + " x" + Utf8Strings.ToString(blocks[i].CountPerFrame) + ranFrames;
        }

        return lines;
    }
}
