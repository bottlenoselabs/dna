// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AppTests : IDisposable
{
    public AppTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        App.IsRunningWhileHidden = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenNoRunningGame_WhenAFrameIsUsed_ThenEachUseIsAProblem()
    {
        Assert.False(App.BeginFrame(out var frame));
        frame.EndUpdate();
        frame.BeginDraw();
        frame.Draw(default(NothingDrawn));
        frame.End();
        _ = Assert.Throws<NullReferenceException>(() => frame.Commands);
        _ = Assert.Throws<NullReferenceException>(() => frame.MemoryGpu);
        _ = Assert.Throws<NullReferenceException>(() => frame.TryGetRenderTarget(out _));
        _ = Assert.Throws<NullReferenceException>(() => frame.ElapsedTime);
        _ = Assert.Throws<NullReferenceException>(() => frame.InputEvents.Length);
        _ = frame.MemoryCpu;

        Assert.Equal(11, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("A frame", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenJobsThatAreNotWaitedFor_WhenTheGameEndsItsUpdateOrTheFrameOrLeavesIt_ThenTheyAreDone()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Jobs = new JobsOptions { WorkerThreadCount = 0 }
        };

        Assert.Equal(0, App.Run<StageGame>(appOptions));

        var stageCount = (StageGame.LastFrame * 2) - 1;
        Assert.Equal(Enumerable.Range(1, stageCount - 1).Select(static x => x * StageJob.BatchCount), StageGame.DoneCounts);
        Assert.Equal(stageCount * StageJob.BatchCount, StageJob.DoneCount);
        Assert.Equal(3, LogMessages.Messages.Count);
        Assert.Contains("before its EndUpdate", LogMessages.Messages[0], StringComparison.Ordinal);
        Assert.Contains("update was ended twice", LogMessages.Messages[1], StringComparison.Ordinal);
        Assert.Contains("began to draw", LogMessages.Messages[2], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void GivenAGameWithADrawJob_WhenItRuns_ThenEachFrameIsDrawnInOrderBesideTheNextUpdate(int workerCount)
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");

        var exitCode = App.Run<DrawJobGame>(CreateDrawJobOptions(workerCount));
        ProfiledFrames.Stop();

        Assert.Equal(0, exitCode);
        Assert.Empty(LogMessages.Messages);
        Assert.Equal(Enumerable.Range(1, DrawJobGame.FrameCount).Select(static x => (long)x), DrawingTest.DrawnFrames);
        Assert.Equal(DrawJobGame.FrameCount, DrawJobGame.DrawnCountAfterTheLastFrame);
        Assert.Equal(Enumerable.Range(0, DrawJobGame.FrameCount).Select(static x => x * StageJob.BatchCount), DrawingTest.JobCounts);
        Assert.Equal(DrawJobGame.FrameCount * StageJob.BatchCount, StageJob.DoneCount);
        Assert.All(DrawingTest.WereBeside, Assert.True);
        Assert.Equal(workerCount == 0 ? Enumerable.Range(1, DrawJobGame.FrameCount) : [], DrawJobGame.DrawnCounts);
        Assert.All(DrawJobGame.DrawTimes, static x => Assert.True(x.IsTimed && x.EndTicks > x.StartTicks));
        Assert.All(DrawJobGame.DrawTimes.Zip(DrawJobGame.UpdateTimes), static x => Assert.True(x.First.StartTicks >= x.Second.EndTicks));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void GivenAGameWithADrawJob_WhenItRuns_ThenItsLastImageIsOfTheLastFrame(int workerCount)
    {
        Memory.Shutdown();
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        TestGpu.SkipUnlessItDraws();

        Assert.Equal(0, App.Run<DrawJobGame>(CreateDrawJobOptions(workerCount)));
        ProfiledFrames.Stop();

        Assert.Equal([DrawJobGame.FrameCount, 0, 0, byte.MaxValue], DrawJobGame.Pixels[..4]);
    }

    [Fact]
    public void GivenAGameWithADrawJob_WhenItMisusesItsFrames_ThenEachIsAProblemAndItsDrawsAreDone()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Jobs = new JobsOptions { WorkerThreadCount = 2 }
        };

        Assert.Equal(0, App.Run<DrawMisusedGame>(appOptions));

        Assert.Equal(1, DrawMisusedGame.DrawnCountAfterWaitIdle);
        Assert.Equal([1L, 3L], DrawingTest.DrawnFrames);
        Assert.Equal(4, LogMessages.Messages.Count);
        Assert.Contains("Draw was called twice", LogMessages.Messages[0], StringComparison.Ordinal);
        Assert.Contains("ended twice", LogMessages.Messages[1], StringComparison.Ordinal);
        Assert.Contains("after its Draw returned", LogMessages.Messages[2], StringComparison.Ordinal);
        Assert.Contains("after its BeginDraw", LogMessages.Messages[3], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFrameThatIsBeingDrawnInAJob_WhenTheNextOneBeginsToDraw_ThenTheFirstIsDrawn()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Jobs = new JobsOptions { WorkerThreadCount = 2 }
        };

        Assert.Equal(0, App.Run<DrawMixedGame>(appOptions));

        Assert.Equal(1, DrawMixedGame.DrawnCountInTheNextDraw);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGameThatDoesNotRunWhileHidden_WhenItAsksTo_ThenItIsSetTo()
    {
        Assert.False(App.IsRunningWhileHidden);

        App.IsRunningWhileHidden = true;

        Assert.True(App.IsRunningWhileHidden);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenMemoryThatIsInitialized_WhenAGameStarts_ThenItFailsAndDoesNotTakeItOver()
    {
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false
        };

        AssertCantStart(appOptions, "one of them already is");

        Assert.True(Memory.IsInitialized);
    }

    [Fact]
    public void GivenMemoryThatIsTooSmall_WhenAGameStarts_ThenItFailsAndInitializesNothing()
    {
        Memory.Shutdown();

        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Memory = new MemoryOptions { MinimumSize = long.MaxValue }
        };

        AssertCantStart(appOptions, "memory");

        Assert.False(Memory.IsInitialized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("../arenaos")]
    public void WhenAGameStartsWithoutAValidId_ThenItFailsAndInitializesNothing(string id)
    {
        Memory.Shutdown();

        AssertCantStart(new AppOptions { Id = Encoding.UTF8.GetBytes(id) }, "needs an id");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenAMissingReplay_WhenAGameStarts_ThenItFailsAndGivesItsMemoryBack()
    {
        Memory.Shutdown();
        var missingReplay = Path.Combine(Path.GetTempPath(), $"dna-missing-{Guid.NewGuid():N}.txt");
        var options = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new AppAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(missingReplay)
            }
        };

        AssertCantStart(options, "couldn't be opened");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenNoWindow_WhenAGameRuns_ThenItDrawsEachFrameAndLeavesNothingInitialized()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = WindowlessGame.Width,
            Height = WindowlessGame.Height
        };

        for (var i = 0; i < 2; i++)
        {
            Array.Clear(WindowlessGame.Pixels);

            Assert.Equal(WindowlessGame.ExitCode, App.Run<WindowlessGame>(appOptions));

            Assert.Equal(WindowlessGame.FrameCount, WindowlessGame.DrawnCount);
            Assert.Equal(Environment.CurrentManagedThreadId, WindowlessGame.ThreadId);
            Assert.False(WindowlessGame.HadWindow);
            Assert.Equal(0, WindowlessGame.AllocatedBytes);
            if (TestGpu.Draws)
            {
                Assert.All(WindowlessGame.Pixels.Chunk(4), static pixel => Assert.Equal([255, 0, 0, 255], pixel));
            }

            Assert.False(App.IsRunning);
            Assert.False(Memory.IsInitialized);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTooLittleMemory_WhenAGameRuns_ThenItWritesWhatIsWrong()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Memory = new MemoryOptions
            {
                Size = 1
            },
            Automation = new AppAutomationOptions
            {
                FrameCount = 2
            }
        };

        Assert.Equal(0, App.Run<MemoryWarningGame>(appOptions));

        Assert.Equal(1, MemoryWarningGame.WarningCountWhileRunning);
        _ = Assert.Single(LogMessages.Messages, static message => message.Contains("is less than the game needs", StringComparison.Ordinal));
        _ = Assert.Single(LogMessages.Messages, static message => message.Contains("'GPU' went over its", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAGameWithoutAWindow_WhenInputIsPushed_ThenTheGameGetsIt()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameCount = 2
            }
        };

        Assert.Equal(0, App.Run<PushedInputGame>(appOptions));

        var keyDown = Assert.Single(PushedInputGame.Events);
        Assert.Equal(InputEventType.KeyDown, keyDown.Type);
        Assert.Equal(Key.W, keyDown.Key);
        Assert.False(Input.IsInitialized);
    }

    [Fact]
    public void GivenAFixedFrameTimeAndCount_WhenAGameRuns_ThenItRunsThatManyFramesOfThatTime()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var frameTime = TimeSpan.FromSeconds(1.0 / 60);
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = frameTime,
                FrameCount = 3
            }
        };

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(0, App.Run<TimedGame>(appOptions));

            Assert.Equal([frameTime, frameTime, frameTime], TimedGame.ElapsedTimes);
        }
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, false)]
    public void WhenAGameStarts_ThenThePlayersDataIsKeptOnlyIfItIsShownAndNotRecordedOrReplayed(
        bool hasWindow,
        bool isShownInStudio,
        bool isRecordingOrReplaying,
        bool expected)
    {
        Assert.Equal(expected, App.KeepsPlayerData(hasWindow, isShownInStudio, isRecordingOrReplaying));
    }

    [Fact]
    public void GivenAGameThatReadItsSettings_WhenItsWindowFillsTheScreenInItsLastFrame_ThenItIsKept()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16]),
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions { FrameCount = 1 }
        };

        Assert.Equal(0, App.Run<FullScreenGame>(appOptions));

        Assert.Equal(90, FullScreenGame.KeptBeforeTheFrameEnds);
        Assert.Equal(1, FullScreenGame.KeptAfterTheFrame);
        Assert.False(Display.Settings.IsFullScreenRead);
    }

    [Theory]
    [InlineData(false, App.FramesInFlight, App.FramesInFlight)]
    [InlineData(true, ProfilerFrames.Length + 1, ProfilerFrames.Length + App.FramesInFlight)]
    public void WhenAGameMakesArraysInItsFramesMemory_ThenEachLivesWhileItsFrameIsUsed(
        bool isProfiled,
        int liveCount,
        int liveCountWhileHeld)
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameMemoryGpuBytes = FrameMemoryGame.FrameMemoryGpuBytes,
            Automation = new AppAutomationOptions
            {
                FrameCount = FrameMemoryGame.FrameCount
            }
        };

        FrameMemoryGame.IsProfiled = isProfiled;

        Assert.Equal(0, App.Run<FrameMemoryGame>(appOptions));

        Assert.Equal(FrameMemoryGame.FrameCount, FrameMemoryGame.LiveFrameCounts.Count);
        Assert.Equal(FrameMemoryGame.FrameCount, FrameMemoryGame.GpuArrayCount);
        Assert.Equal(FrameMemoryGame.GeneralBytes[App.FramesInFlight], FrameMemoryGame.GeneralBytes[^1]);
        for (var i = 0; i < FrameMemoryGame.FrameCount; i++)
        {
            var number = i + 1;
            Assert.True(FrameMemoryGame.LastFinishedFrames[i] >= number - App.FramesInFlight);
            Assert.Equal(Math.Min(number, number <= FrameMemoryGame.HeldFrame ? liveCount : liveCountWhileHeld), FrameMemoryGame.LiveFrameCounts[i]);
        }

        Assert.Empty(LogMessages.Messages);
        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenAGameThatLeavesFramesUnended_WhenItRunsTwice_ThenEachRunCountsEveryFrameFromOne()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameCount = NumberedGame.FrameCount
            }
        };

        for (var run = 0; run < 2; run++)
        {
            Assert.Equal(0, App.Run<NumberedGame>(appOptions));

            Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7], NumberedGame.LastProfiledNumbers);
        }

        ProfiledFrames.Stop();
        Assert.Equal(2 * NumberedGame.UnendedFrameCount, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("before the last one was ended", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAProfilerThatRecords_WhenAGameRuns_ThenAFrameHasTheTimeTheGpuTook()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone(out var hasTimes);
        Assert.SkipUnless(hasTimes, "This computer's driver can't give the GPU's times.");
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = TimeSpan.FromSeconds(1.0 / 60),
                FrameCount = GpuTimedGame.FrameLimit
            }
        };
        var before = Stopwatch.GetTimestamp();

        Assert.Equal(0, App.Run<GpuTimedGame>(appOptions));

        var after = Stopwatch.GetTimestamp();
        ProfiledFrames.Stop();
        Assert.InRange(GpuTimedGame.StartTicks, before, GpuTimedGame.EndTicks - 1);
        Assert.InRange(GpuTimedGame.EndTicks, before, after);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATimeHistory_WhenAGameRuns_ThenEachFrameHasTheTimesOfItsStagesInOrder()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new AppAutomationOptions { FrameCount = StageTimedGame.FrameCount }
        };

        var exitCode = App.Run<StageTimedGame>(appOptions);
        ProfiledFrames.Stop();

        Assert.Equal(0, exitCode);
        for (var frame = 2L; frame < StageTimedGame.FrameCount; frame++)
        {
            var input = StageTimedGame.Times[(frame, ProfilerStage.Input)];
            var update = StageTimedGame.Times[(frame, ProfilerStage.Update)];
            var draw = StageTimedGame.Times[(frame, ProfilerStage.Draw)];
            var gpuWait = StageTimedGame.Times[(frame, ProfilerStage.GpuWait)];
            var isDrawn = frame is not (StageTimedGame.FrameWithoutADraw or StageTimedGame.UnendedFrame);
            var isTwoAfterASubmittedFrame = frame is > App.FramesInFlight and not (StageTimedGame.UnendedFrame + App.FramesInFlight);
            Assert.InRange(input.EndTicks, input.StartTicks + 1, update.StartTicks);
            Assert.True(update.EndTicks > update.StartTicks);
            Assert.Equal(isDrawn, draw.IsTimed);
            Assert.True(!isDrawn || (draw.StartTicks >= update.EndTicks && draw.EndTicks > draw.StartTicks));
            Assert.Equal(isTwoAfterASubmittedFrame, gpuWait.IsTimed);
            Assert.True(gpuWait.EndTicks <= input.EndTicks);
            if (StageTimedGame.TicksAfterTheEnd.TryGetValue(frame, out var ticksAfterTheEnd))
            {
                Assert.True(Math.Max(update.EndTicks, draw.EndTicks) <= ticksAfterTheEnd);
            }
        }

        for (var frame = 3L; frame < StageTimedGame.FrameCount; frame++)
        {
            Assert.Equal(StageTimedGame.Times[(frame - 1, ProfilerStage.Input)].EndTicks, StageTimedGame.Times[(frame, ProfilerStage.Input)].StartTicks);
        }
    }

    [Fact]
    public void GivenMetal_WhenAGameRuns_ThenItMeasuresTheMemoryOfItsGpu()
    {
        Assert.SkipUnless(GpuDevice.Api == GpuApi.Metal, "Only Metal says how much of the GPU's memory is used.");
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = TimeSpan.FromSeconds(1.0 / 60),
                FrameCount = 2
            }
        };

        Assert.Equal(0, App.Run<GpuMeasuredGame>(appOptions));

        Assert.True(GpuMeasuredGame.GpuBytes > 0);
    }

    [Fact]
    public void GivenAFrameTimeBudget_WhenAGameRuns_ThenItIsTheBudgetOfTheProfilersFrame()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var automation = new AppAutomationOptions
        {
            FrameCount = Profiler.AverageFrameCount + 2
        };
        var budgetedOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(16),
            Automation = automation
        };
        var plainOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = automation
        };

        Assert.Equal(0, App.Run<BudgetedGame>(budgetedOptions));
        var budgetSeconds = BudgetedGame.FrameTimeBudgetSeconds;
        var givenShare = BudgetedGame.GivenBudgetShare;
        Assert.Equal(0, App.Run<BudgetedGame>(plainOptions));
        var plainBudgetSeconds = BudgetedGame.FrameTimeBudgetSeconds;
        var plainGivenShare = BudgetedGame.GivenBudgetShare;
        Profiler.Stop();
        ProfiledFrames.Stop();

        Assert.Equal(0.016f, budgetSeconds, 0.000001f);
        Assert.Equal(0.25f, givenShare, 0.000001f);
        Assert.Equal(0f, plainBudgetSeconds);
        Assert.Equal(0.25f, plainGivenShare, 0.000001f);
    }

    [Fact]
    public void GivenABlockOverItsBudgetOverTheRun_WhenAGameWithHardBudgetsRuns_ThenItFails()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var hardAutomation = new AppAutomationOptions
        {
            FrameCount = 10,
            AreBudgetsHard = true
        };
        var softAutomation = new AppAutomationOptions
        {
            FrameCount = 10
        };
        var hardOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(2),
            Automation = hardAutomation
        };
        var softOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(2),
            Automation = softAutomation
        };

        var hardExitCode = App.Run<OverBudgetGame>(hardOptions);
        var softExitCode = App.Run<OverBudgetGame>(softOptions);
        Profiler.Stop();
        ProfiledFrames.Stop();

        Assert.NotEqual(0, hardExitCode);
        Assert.Equal(0, softExitCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void GivenADrawJobWhoseJobsTakeMoreThanItsBudget_WhenAGameWithHardBudgetsRuns_ThenItFails(int workerCount)
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var automation = new AppAutomationOptions
        {
            FrameCount = 10,
            AreBudgetsHard = true
        };
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(2),
            Jobs = new JobsOptions { WorkerThreadCount = workerCount },
            Automation = automation
        };

        var exitCode = App.Run<SlowDrawGame>(appOptions);
        Profiler.Stop();
        ProfiledFrames.Stop();

        Assert.NotEqual(0, exitCode);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The block 'Draw job' took", message, StringComparison.Ordinal);
        Assert.Contains("more than its budget of 25.0%", message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAGameHasADrawJob_ThenSubmittingItIsNotInItsTime()
    {
        Memory.Shutdown();
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        TestGpu.SkipUnlessItDraws();
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions { FrameCount = Profiler.AverageFrameCount }
        };

        var exitCode = App.Run<SlowDrawTimedGame>(appOptions);
        ProfiledFrames.Stop();

        Assert.Equal(0, exitCode);
        Assert.InRange(SlowDrawTimedGame.JobSeconds, (Profiler.AverageFrameCount - 1) * 0.001, SlowDrawTimedGame.StageSeconds - 0.000001);
    }

    [Fact]
    public void GivenAFrameThatIsDrawnInAJob_WhenTheNextOneDrawsWithoutOne_ThenTheJobIsCountedOnce()
    {
        Memory.Shutdown();
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions { FrameCount = Profiler.AverageFrameCount }
        };

        var exitCode = App.Run<DrawAlternatingGame>(appOptions);
        ProfiledFrames.Stop();

        Assert.Equal(0, exitCode);
        Assert.Equal(1, DrawAlternatingGame.DrawJob.CountPerFrame);
        Assert.Equal(Profiler.AverageFrameCount / 2, DrawAlternatingGame.DrawJob.RanFrameCount);
    }

    [Fact]
    public void GivenHardBudgetsWithoutAFrameTimeBudget_WhenAGameStarts_ThenItFailsAndInitializesNothing()
    {
        Memory.Shutdown();
        var automation = new AppAutomationOptions
        {
            AreBudgetsHard = true
        };
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = automation
        };

        AssertCantStart(appOptions, "the game's options have no FrameTimeBudget");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenAFrameTimeBelowZero_WhenAGameStarts_ThenItFailsAndInitializesNothing()
    {
        Memory.Shutdown();
        var automation = new AppAutomationOptions
        {
            FrameTime = TimeSpan.FromMilliseconds(-1)
        };
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = automation
        };

        AssertCantStart(appOptions, "A frame's time can't be less than 0");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenAFrameCountBelowZero_WhenAGameStarts_ThenItFailsAndInitializesNothing()
    {
        Memory.Shutdown();
        var automation = new AppAutomationOptions
        {
            FrameCount = -1
        };
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = automation
        };

        AssertCantStart(appOptions, "The number of frames to run can't be less than 0");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenNoWindowAndNoWidth_WhenAGameStarts_ThenItFailsAndLeavesNothingInitialized()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 0
        };

        AssertCantStart(appOptions, "texture");

        Assert.False(Memory.IsInitialized);
        Assert.False(GpuDevice.IsInitialized);
    }

    [Fact]
    public void GivenAGpuFrameMemorySizeBelowZero_WhenAGameStarts_ThenItFailsAndLeavesNothingInitialized()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            FrameMemoryGpuBytes = -1
        };

        AssertCantStart(appOptions, "A frame's GPU memory can't have -1 bytes");

        Assert.False(Memory.IsInitialized);
        Assert.False(GpuDevice.IsInitialized);
    }

    private static ErrorCode InitializeGpuAlone()
    {
        return InitializeGpuAlone(out _);
    }

    private static AppOptions CreateDrawJobOptions(int workerCount)
    {
        return new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = DrawJobGame.Width,
            Height = DrawJobGame.Height,
            Jobs = new JobsOptions { WorkerThreadCount = workerCount },
            Automation = new AppAutomationOptions { FrameCount = DrawJobGame.FrameCount }
        };
    }

    private static ErrorCode InitializeGpuAlone(out bool hasTimes)
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        hasTimes = GpuBackend.HasTimes;
        GpuDevice.Shutdown();
        Memory.Shutdown();
        return result.IsError ? result.Error.Code : ErrorCode.None;
    }

    private static void AssertCantStart(in AppOptions options, string reason)
    {
        UnusedGame.RunCount = 0;

        Assert.NotEqual(0, App.Run<UnusedGame>(options));

        Assert.Equal(0, UnusedGame.RunCount);
        Assert.False(App.IsRunning);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The game couldn't start", message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
    }
}
