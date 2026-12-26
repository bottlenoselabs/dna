// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class GameTests : IDisposable
{
    public GameTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Game.IsRunningWhileHidden = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void AFrameWithoutARunningGameIsAProblem()
    {
        Assert.False(Game.BeginFrame(out var frame));
        frame.End();
        _ = Assert.Throws<NullReferenceException>(() => frame.Commands);
        _ = Assert.Throws<NullReferenceException>(() => frame.TryGetRenderTarget(out _));
        _ = Assert.Throws<NullReferenceException>(() => frame.ElapsedTime);

        Assert.Equal(5, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("A frame was", message, StringComparison.Ordinal));
    }

    [Fact]
    public void AGameOnlyRunsWhileHiddenIfItAsksTo()
    {
        Assert.False(Game.IsRunningWhileHidden);

        Game.IsRunningWhileHidden = true;

        Assert.True(Game.IsRunningWhileHidden);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AGameDoesntTakeOverMemoryThatIsInitialized()
    {
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false
        };

        AssertCantStart(gameOptions, "one of them already is");

        Assert.True(Memory.IsInitialized);
    }

    [Fact]
    public void AGameThatCantStartInitializesNothing()
    {
        Memory.Shutdown();

        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Memory = new MemoryOptions { MinimumSize = long.MaxValue }
        };

        AssertCantStart(gameOptions, "memory");

        Assert.False(Memory.IsInitialized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("../arenaos")]
    public void AGameWithoutAnIdCantStart(string id)
    {
        Memory.Shutdown();

        AssertCantStart(new GameOptions { Id = Encoding.UTF8.GetBytes(id) }, "needs an id");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AGameThatCantStartGivesItsMemoryBack()
    {
        Memory.Shutdown();
        var missingReplay = Path.Combine(Path.GetTempPath(), $"dna-missing-{Guid.NewGuid():N}.txt");
        var options = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new GameAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(missingReplay)
            }
        };

        AssertCantStart(options, "couldn't be opened");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AGameRunsWithoutAWindow()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = WindowlessGame.Width,
            Height = WindowlessGame.Height
        };

        for (var i = 0; i < 2; i++)
        {
            Array.Clear(WindowlessGame.Pixels);

            Assert.Equal(WindowlessGame.ExitCode, Game.Run<WindowlessGame>(gameOptions));

            Assert.Equal(WindowlessGame.FrameCount, WindowlessGame.DrawnCount);
            Assert.Equal(Environment.CurrentManagedThreadId, WindowlessGame.ThreadId);
            Assert.False(WindowlessGame.HadWindow);
            Assert.Equal(0, WindowlessGame.AllocatedBytes);
            if (TestGpu.Draws)
            {
                Assert.All(WindowlessGame.Pixels.Chunk(4), static pixel => Assert.Equal([255, 0, 0, 255], pixel));
            }

            Assert.False(Game.IsRunning);
            Assert.False(Memory.IsInitialized);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AGameWritesWhatIsWrongWithItsMemory()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Memory = new MemoryOptions
            {
                Size = 1
            },
            Automation = new GameAutomationOptions
            {
                FrameCount = 2
            }
        };

        Assert.Equal(0, Game.Run<MemoryWarningGame>(gameOptions));

        Assert.Equal(1, MemoryWarningGame.WarningCountWhileRunning);
        _ = Assert.Single(LogMessages.Messages, static message => message.Contains("is less than the game needs", StringComparison.Ordinal));
        _ = Assert.Single(LogMessages.Messages, static message => message.Contains("'GPU' went over its", StringComparison.Ordinal));
    }

    [Fact]
    public void AGameWithoutAWindowGetsPushedInput()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                FrameCount = 2
            }
        };

        Assert.Equal(0, Game.Run<PushedInputGame>(gameOptions));

        var keyDown = Assert.Single(PushedInputGame.Events);
        Assert.Equal(InputEventType.KeyDown, keyDown.Type);
        Assert.Equal(Key.W, keyDown.Key);
        Assert.False(Input.IsInitialized);
    }

    [Fact]
    public void AGameCanRunAFixedNumberOfFramesOfAFixedTime()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var frameTime = TimeSpan.FromSeconds(1.0 / 60);
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                FrameTime = frameTime,
                FrameCount = 3
            }
        };

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(0, Game.Run<TimedGame>(gameOptions));

            Assert.Equal([frameTime, frameTime, frameTime], TimedGame.ElapsedTimes);
        }
    }

    [Fact]
    public void AGameMeasuresTheMemoryOfItsGpu()
    {
        Assert.SkipUnless(GpuDevice.Api == GpuApi.Metal, "Only Metal says how much of the GPU's memory is used.");
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                FrameTime = TimeSpan.FromSeconds(1.0 / 60),
                FrameCount = 2
            }
        };

        Assert.Equal(0, Game.Run<GpuMeasuredGame>(gameOptions));

        Assert.True(GpuMeasuredGame.GpuBytes > 0);
    }

    [Fact]
    public void AGamesFrameTimeBudgetIsTheBudgetOfTheProfilersFrame()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var automation = new GameAutomationOptions
        {
            FrameCount = Profiler.AverageFrameCount + 2
        };
        var budgetedOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(16),
            Automation = automation
        };
        var plainOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = automation
        };

        Assert.Equal(0, Game.Run<BudgetedGame>(budgetedOptions));
        var budgetSeconds = BudgetedGame.FrameTimeBudgetSeconds;
        var givenShare = BudgetedGame.GivenBudgetShare;
        Assert.Equal(0, Game.Run<BudgetedGame>(plainOptions));
        var plainBudgetSeconds = BudgetedGame.FrameTimeBudgetSeconds;
        var plainGivenShare = BudgetedGame.GivenBudgetShare;
        Profiler.Stop();
        Profiler.MarkFrame();

        Assert.Equal(0.016f, budgetSeconds, 0.000001f);
        Assert.Equal(0.25f, givenShare, 0.000001f);
        Assert.Equal(0f, plainBudgetSeconds);
        Assert.Equal(0.25f, plainGivenShare, 0.000001f);
    }

    [Fact]
    public void AGameFailsWhenItsBudgetsAreHardAndABlockIsOverItsBudgetOverTheRun()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var hardAutomation = new GameAutomationOptions
        {
            FrameCount = 10,
            AreBudgetsHard = true
        };
        var softAutomation = new GameAutomationOptions
        {
            FrameCount = 10
        };
        var hardOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(2),
            Automation = hardAutomation
        };
        var softOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            FrameTimeBudget = TimeSpan.FromMilliseconds(2),
            Automation = softAutomation
        };

        var hardExitCode = Game.Run<OverBudgetGame>(hardOptions);
        var softExitCode = Game.Run<OverBudgetGame>(softOptions);
        Profiler.Stop();
        Profiler.MarkFrame();

        Assert.NotEqual(0, hardExitCode);
        Assert.Equal(0, softExitCode);
    }

    [Fact]
    public void AFrameTimeBelowZeroIsntAllowed()
    {
        Memory.Shutdown();
        var automation = new GameAutomationOptions
        {
            FrameTime = TimeSpan.FromMilliseconds(-1)
        };
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = automation
        };

        AssertCantStart(gameOptions, "A frame's time can't be less than 0");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AFrameCountBelowZeroIsntAllowed()
    {
        Memory.Shutdown();
        var automation = new GameAutomationOptions
        {
            FrameCount = -1
        };
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = automation
        };

        AssertCantStart(gameOptions, "The number of frames to run can't be less than 0");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AWindowlessGameNeedsASizeThatWorks()
    {
        Memory.Shutdown();
        var gpu = InitializeGpuAlone();
        Assert.SkipWhen(gpu == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 0
        };

        AssertCantStart(gameOptions, "texture");

        Assert.False(Memory.IsInitialized);
        Assert.False(GpuDevice.IsInitialized);
    }

    private static ErrorCode InitializeGpuAlone()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        return result.IsError ? result.Error.Code : ErrorCode.None;
    }

    private static void AssertCantStart(in GameOptions options, string reason)
    {
        UnusedGame.RunCount = 0;

        Assert.NotEqual(0, Game.Run<UnusedGame>(options));

        Assert.Equal(0, UnusedGame.RunCount);
        Assert.False(Game.IsRunning);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The game couldn't start", message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
    }
}
