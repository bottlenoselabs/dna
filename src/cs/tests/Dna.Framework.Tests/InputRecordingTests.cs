// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputRecordingTests : IDisposable
{
    private const string Recording = """
        1 Time 0.0166667
        2 Time 0.0166667
        2 MouseMove 10.5 20 1 -2
        2 KeyDown W
        2 MouseButtonDown Left
        3 Time 0.0166667
        3 KeyUp W
        3 MouseWheel 0 1.5

        """;

    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-input-" + Guid.NewGuid().ToString("N") + ".txt");

    public InputRecordingTests()
    {
        LogMessages.Capture();
        Memory.Shutdown();
    }

    public void Dispose()
    {
        System.IO.File.Delete(_path);
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void AGameRecordsEachFramesTimeAndInput()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                FrameTime = TimeSpan.FromTicks(166667),
                FrameCount = 3,
                RecordInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, Game.Run<RecordedGame>(gameOptions));

        Assert.Equal(Recording.ReplaceLineEndings("\n"), System.IO.File.ReadAllText(_path));
        Assert.Equal(5, RecordedGame.Events.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AReplayGivesTheGameTheSameTimeAndInput()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var recordOptions = new GameOptions
        {
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                FrameTime = TimeSpan.FromTicks(166667),
                FrameCount = 3,
                RecordInput = Encoding.UTF8.GetBytes(_path)
            }
        };
        Assert.Equal(0, Game.Run<RecordedGame>(recordOptions));
        var recordedEvents = RecordedGame.Events.ToArray();
        var recordedTimes = RecordedGame.ElapsedTimes.ToArray();
        var replayOptions = new GameOptions
        {
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, Game.Run<RecordedGame>(replayOptions));

        Assert.Equal(recordedEvents, RecordedGame.Events);
        Assert.Equal(recordedTimes, RecordedGame.ElapsedTimes);
        Assert.Equal(new Vector2(10.5f, 20), RecordedGame.Events[^1].Event.MousePosition);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AWrittenReplayCanSkipFramesAndTimes()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(_path, "# Press space in the fifth frame.\r\n\r\n5 KeyDown Space\r\n");
        var frameTime = TimeSpan.FromMilliseconds(10);
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new GameAutomationOptions
            {
                FrameTime = frameTime,
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, Game.Run<RecordedGame>(gameOptions));

        Assert.Equal(Enumerable.Repeat(frameTime, 5), RecordedGame.ElapsedTimes);
        var (frame, inputEvent) = Assert.Single(RecordedGame.Events);
        Assert.Equal(5, frame);
        Assert.Equal(Key.Space, inputEvent.Key);
    }

    [Theory]
    [InlineData("1 Time 0.5\n2 Jump\n", "Line 2 ")]
    [InlineData("2 KeyDown A\n1 KeyUp A\n", "Line 2 ")]
    [InlineData("1 KeyDown Q W\n", "Line 1 ")]
    public void AGameWithADamagedReplayDoesntStart(string text, string reason)
    {
        System.IO.File.WriteAllText(_path, text);
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Automation = new GameAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        AssertCantStart(gameOptions, reason);

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AGameWithAMissingReplayDoesntStart()
    {
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Automation = new GameAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        AssertCantStart(gameOptions, "couldn't be opened");
    }

    [Fact]
    public void AGameThatCantRecordDoesntStart()
    {
        var path = Path.Combine(_path, "missing", "input.txt");
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Automation = new GameAutomationOptions
            {
                RecordInput = Encoding.UTF8.GetBytes(path)
            }
        };

        AssertCantStart(gameOptions, "couldn't be created");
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
        Assert.NotEqual(0, Game.Run<UnusedGame>(options));

        Assert.False(Game.IsRunning);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The game couldn't start", message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
    }
}
