// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class WorldFileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-world-" + Guid.NewGuid().ToString("N") + ".txt");
    private readonly string _recording = Path.Combine(Path.GetTempPath(), "dna-input-" + Guid.NewGuid().ToString("N") + ".txt");

    public WorldFileTests()
    {
        Memory.Shutdown();
        LogMessages.Capture();
    }

    public void Dispose()
    {
        System.IO.File.Delete(_path);
        System.IO.File.Delete(_recording);
        HashedGame.DifferentWorldFrame = 0;
        HashedGame.IsDrawnInAJob = false;
        HashedGame.HasSecondWorld = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenANumberOfFrames_WhenAGameRuns_ThenItsWorldIsWrittenAfterTheLast(bool isDrawnInAJob)
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        HashedGame.IsDrawnInAJob = isDrawnInAJob;
        HashedGame.DifferentWorldFrame = 3;

        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(3)));

        var lines = System.IO.File.ReadAllLines(_path);
        Assert.Equal(["Frame 3", "World Hashed progressed 0 times"], lines[..2]);
        Assert.Contains("Singleton TestRecord.Runs 1", lines);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAReplay_WhenItsStateDiffers_ThenTheWorldOfThatFrameIsWritten()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(4, _recording)));
        HashedGame.DifferentWorldFrame = 2;

        Assert.Equal(1, App.Run<HashedGame>(CreateOptions(0, null, _recording)));

        var lines = System.IO.File.ReadAllLines(_path);
        Assert.Equal("Frame 2", lines[0]);
        Assert.Contains("Singleton TestRecord.Runs 1", lines);
    }

    [Fact]
    public void GivenAReplay_WhenItPlaysTheSame_ThenTheWorldOfItsLastFrameIsWritten()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(4, _recording)));
        System.IO.File.Delete(_path);

        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(0, null, _recording)));

        Assert.Equal("Frame 4", System.IO.File.ReadAllLines(_path)[0]);
    }

    [Fact]
    public void GivenAReplayAndANumberOfFrames_WhenTheReplayIsLonger_ThenTheWorldOfThatFrameIsWritten()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(4, _recording)));

        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(2, null, _recording)));

        Assert.Equal("Frame 2", System.IO.File.ReadAllLines(_path)[0]);
    }

    [Fact]
    public void GivenTwoWorlds_WhenAGameRuns_ThenBothAreWritten()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        HashedGame.HasSecondWorld = true;

        Assert.Equal(0, App.Run<HashedGame>(CreateOptions(1)));

        var worlds = System.IO.File.ReadAllLines(_path).Where(static line => line.StartsWith("World ", StringComparison.Ordinal));
        Assert.Equal(["World Hashed progressed 0 times", "World Second progressed 0 times"], worlds);
    }

    [Fact]
    public async Task GivenAWorldFileOnTheCommandLine_WhenAGameIsStarted_ThenItIsWritten()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, ["--no-gpu", "--world-file", _path]) { UseShellExecute = false };
        start.Environment[WithoutGpuProcess.Variable] = "1";

        using var process = SystemProcess.Start(start)!;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(WithoutGpuGame.WithoutGpu, process.ExitCode);
        Assert.Equal(["Frame 1"], await System.IO.File.ReadAllLinesAsync(_path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void GivenNoLastFrame_WhenAGameStarts_ThenItIsAnError()
    {
        Assert.Equal(1, App.Run<HashedGame>(CreateOptions(0)));

        Assert.Contains("it needs a number of frames to run", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(System.IO.File.Exists(_path));
    }

    [Fact]
    public void WhenAGameEndsBeforeItsLastFrame_ThenItFailsBecauseNoWorldWasWritten()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");

        Assert.Equal(1, App.Run<WindowlessGame>(CreateOptions(WindowlessGame.FrameCount + 1)));

        Assert.Contains("The world file wasn't written", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(System.IO.File.Exists(_path));
    }

    [Fact]
    public void GivenAFolderThatIsNotThere_WhenAGameRuns_ThenItFails()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");

        Assert.Equal(1, App.Run<HashedGame>(CreateOptions(2, null, null, _path + "/world.txt")));

        Assert.Contains("The worlds of frame 2 couldn't be written", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static ErrorCode InitializeGpuAlone()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = Gpu.Initialize(default);
        Gpu.Shutdown();
        Memory.Shutdown();
        return result.IsError ? result.Error.Code : ErrorCode.None;
    }

    private AppOptions CreateOptions(
        long frameCount,
        string? recordInput = null,
        string? replayInput = null,
        string? worldFile = null)
    {
        var automation = new AppAutomationOptions
        {
            FrameTime = TimeSpan.FromTicks(166667),
            FrameCount = frameCount,
            RecordInput = Encoding.UTF8.GetBytes(recordInput ?? string.Empty),
            ReplayInput = Encoding.UTF8.GetBytes(replayInput ?? string.Empty),
            WorldFile = Encoding.UTF8.GetBytes(worldFile ?? _path)
        };
        return new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = WindowlessGame.Width,
            Height = WindowlessGame.Height,
            Automation = automation
        };
    }
}
