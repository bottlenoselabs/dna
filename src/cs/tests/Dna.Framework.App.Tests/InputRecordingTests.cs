// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputRecordingTests : IDisposable
{
    private const string Recording = """
        1 Time 0.0166667
        1 Size 16 16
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
        Memory.Shutdown();
        LogMessages.Capture();
    }

    public void Dispose()
    {
        System.IO.File.Delete(_path);
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void WhenAGameIsRecorded_ThenTheRecordingHasEachFramesTimeAndInput()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = TimeSpan.FromTicks(166667),
                FrameCount = 3,
                RecordInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, App.Run<RecordedGame>(appOptions));

        Assert.Equal(Recording.ReplaceLineEndings("\n"), System.IO.File.ReadAllText(_path));
        Assert.Equal(5, RecordedGame.Events.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenARecording_WhenItIsReplayed_ThenTheGameGetsTheSameTimeAndInput()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var recordOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = TimeSpan.FromTicks(166667),
                FrameCount = 3,
                RecordInput = Encoding.UTF8.GetBytes(_path)
            }
        };
        Assert.Equal(0, App.Run<RecordedGame>(recordOptions));
        var recordedEvents = RecordedGame.Events.ToArray();
        var recordedTimes = RecordedGame.ElapsedTimes.ToArray();
        var replayOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, App.Run<RecordedGame>(replayOptions));

        Assert.Equal(recordedEvents, RecordedGame.Events);
        Assert.Equal(recordedTimes, RecordedGame.ElapsedTimes);
        Assert.Equal(new Vector2(10.5f, 20), RecordedGame.Events[^1].Event.MousePosition);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGameWithTheDevUi_WhenItsKeysArePressed_ThenTheGameGetsOnlyTheOthersAndARecordingHasAll()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var recordOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 640,
            Height = 360,
            Automation = new AppAutomationOptions
            {
                FrameCount = 3,
                RecordInput = Encoding.UTF8.GetBytes(_path)
            }
        };
        Assert.Equal(0, App.Run<DevUiGame>(recordOptions));
        var keys = DevUiGame.Keys.ToArray();
        var pausedFrames = DevUiGame.PausedFrames.ToArray();
        var replayOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 640,
            Height = 360,
            Automation = new AppAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, App.Run<DevUiGame>(replayOptions));

        Assert.Equal([Key.A, Key.W], keys);
        Assert.Equal([false, true, false], pausedFrames);
        Assert.Equal(keys, DevUiGame.Keys);
        Assert.Equal(pausedFrames, DevUiGame.PausedFrames);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void WhenAGameRuns_ThenItKnowsWhetherItIsRecordingOrReplaying(bool isRecording, bool isReplaying)
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(_path, "1 KeyDown Space\n");
        var path = Encoding.UTF8.GetBytes(_path);
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameCount = 1,
                RecordInput = isRecording ? path : default,
                ReplayInput = isReplaying ? path : default
            }
        };

        Assert.Equal(0, App.Run<RecordedGame>(appOptions));

        Assert.Equal(isRecording || isReplaying, RecordedGame.WasRecordingOrReplaying);
        Assert.Equal(isReplaying, RecordedGame.WasReplaying);
        Assert.Equal(isReplaying, RecordedGame.WasDisplayReplaying);
        Assert.Equal(isRecording || isReplaying, RecordedGame.WasMultiplayerRecordingOrReplaying);
        Assert.False(RecordedGame.WasPlayerDataKept);
        Assert.False(App.IsRecordingOrReplaying);
        Assert.False(App.IsReplaying);
        Assert.False(Display.Settings.IsReplaying);
        Assert.False(Multiplayer.IsRecordingOrReplaying);
        Assert.False(RecordedGame.HadWindow);
    }

    [Fact]
    public void GivenAGameThatChangedTheDisplay_WhenItEnds_ThenTheNextGameStartsWithoutItsSettings()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Display.IsFullScreen = true;
        Display.IsMouseKeptInWindow = true;
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions { FrameCount = 1 }
        };

        Assert.Equal(0, App.Run<RecordedGame>(appOptions));

        Assert.False(Display.IsFullScreen);
        Assert.False(Display.IsMouseKeptInWindow);
    }

    [Fact]
    public void GivenAWrittenReplayThatSkipsFramesAndTimes_WhenItIsReplayed_ThenTheGameRunsEachFrame()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(_path, "# Press space in the fifth frame.\r\n\r\n5 KeyDown Space\r\n");
        var frameTime = TimeSpan.FromMilliseconds(10);
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = frameTime,
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        Assert.Equal(0, App.Run<RecordedGame>(appOptions));

        Assert.Equal(Enumerable.Repeat(frameTime, 5), RecordedGame.ElapsedTimes);
        var (frame, inputEvent) = Assert.Single(RecordedGame.Events);
        Assert.Equal(5, frame);
        Assert.Equal(Key.Space, inputEvent.Key);
    }

    [Fact]
    public void GivenAGameThatHashesItsState_WhenItIsRecorded_ThenTheRecordingHasEachFramesHash()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");

        Assert.Equal(0, App.Run<HashedGame>(CreateRecordOptions()));

        var lines = System.IO.File.ReadAllLines(_path);
        var states = lines.Where(line => line.Contains(" State ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(["1 ", "2 ", "3 ", "4 ", "5 "], states.Select(line => line[..2]));
        Assert.Equal(5, states.Distinct().Count());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenARecordingWithStates_WhenTheSameGameReplaysIt_ThenItHasTheSameStates()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateRecordOptions()));

        Assert.Equal(0, App.Run<HashedGame>(CreateReplayOptions()));

        Assert.Equal(5, HashedGame.FrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenARecordingWithStates_WhenTheReplayIsDrawnInTheOtherWay_ThenItHasTheSameStates(bool isRecordedWithDrawJobs)
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        HashedGame.IsDrawnInAJob = isRecordedWithDrawJobs;
        Assert.Equal(0, App.Run<HashedGame>(CreateRecordOptions()));

        HashedGame.IsDrawnInAJob = !isRecordedWithDrawJobs;
        Assert.Equal(0, App.Run<HashedGame>(CreateReplayOptions()));
        HashedGame.IsDrawnInAJob = false;

        Assert.Equal(5, HashedGame.FrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenABinaryRecordingWithStates_WhenTheSameGameReplaysIt_ThenItHasTheSameStates()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var path = Encoding.UTF8.GetBytes(_path[..^4]);
        var recording = new AppAutomationOptions
        {
            FrameCount = 5,
            RecordInput = path
        };
        var recordOptions = CreateRecordOptions() with { Automation = recording };
        var replayOptions = CreateReplayOptions() with { Automation = new AppAutomationOptions { ReplayInput = path } };

        Assert.Equal(0, App.Run<HashedGame>(recordOptions));
        Assert.True(InputRecordingFile.IsBinary(System.IO.File.ReadAllBytes(_path[..^4])));
        Assert.Equal(0, App.Run<HashedGame>(replayOptions));
        System.IO.File.Delete(_path[..^4]);

        Assert.Equal(5, HashedGame.FrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenARecordingWithStates_WhenTheGamesStateDiffers_ThenTheReplayStopsThereWithAnError()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateRecordOptions()));
        HashedGame.DifferentFrame = 3;

        var exitCode = App.Run<HashedGame>(CreateReplayOptions());
        HashedGame.DifferentFrame = 0;

        Assert.Equal(1, exitCode);
        Assert.Equal(3, HashedGame.FrameCount);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The replay stops at frame 3, because the game's state differs", message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenARecordingWithStates_WhenTheGamesWorldDiffers_ThenTheReplayStopsThere()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateRecordOptions()));
        HashedGame.DifferentWorldFrame = 3;

        var exitCode = App.Run<HashedGame>(CreateReplayOptions());
        HashedGame.DifferentWorldFrame = 0;

        Assert.Equal(1, exitCode);
        Assert.Equal(3, HashedGame.FrameCount);
    }

    [Fact]
    public void GivenARecordingWithStates_WhenTheGameHashesNoState_ThenTheReplayStopsWithAnError()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.Equal(0, App.Run<HashedGame>(CreateRecordOptions()));
        HashedGame.IsHashing = false;

        var exitCode = App.Run<HashedGame>(CreateReplayOptions());
        HashedGame.IsHashing = true;

        Assert.Equal(1, exitCode);
        Assert.Equal(1, HashedGame.FrameCount);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The replay stops at frame 1, because the game added nothing", message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAReplayWithoutStates_WhenAGameReplaysIt_ThenItIsNotChecked()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(_path, "5 Time 0.01\n");

        Assert.Equal(0, App.Run<HashedGame>(CreateReplayOptions()));

        Assert.Equal(5, HashedGame.FrameCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData("1 Time 0.5\n2 Jump\n", "Line 2 ")]
    [InlineData("2 KeyDown A\n1 KeyUp A\n", "Line 2 ")]
    [InlineData("1 KeyDown Q W\n", "Line 1 ")]
    [InlineData("1 Size 1280\n", "Line 1 ")]
    [InlineData("1 Size 1280 0\n", "Line 1 ")]
    [InlineData("1 Size -1 720\n", "Line 1 ")]
    [InlineData("1 Size 1280 16385\n", "Line 1 ")]
    [InlineData("1 Size 1280 720 1\n", "Line 1 ")]
    [InlineData("2 MouseMoveTo \"A\" > \"B\"\n2 MouseMoveTo \"A\" > \"C\"\n", "Line 2 ")]
    [InlineData("1 Host 0\n", "Line 1 ")]
    [InlineData("1 Join 10.0.0.1\n", "Line 1 ")]
    [InlineData("1 Match 00\n", "Line 1 ")]
    [InlineData("1 Packet 10.0.0.1:1 0g\n", "Line 1 ")]
    [InlineData("1 Packet 10.0.0.1:1 000\n", "Line 1 ")]
    public void GivenADamagedReplay_WhenAGameStarts_ThenItFails(string text, string reason)
    {
        System.IO.File.WriteAllText(_path, text);
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new AppAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        AssertCantStart(appOptions, reason);

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void GivenAPacketThatIsTooBig_WhenAGameStarts_ThenItFails()
    {
        var packet = new string('0', 2 * (UdpSocket.MostPacketBytes + 1));
        System.IO.File.WriteAllText(_path, $"1 Packet 10.0.0.1:1 {packet}\n");

        AssertCantStart(CreateReplayOptions(), "Line 1 ");
    }

    [Theory]
    [InlineData("1 Host 4000\n", true, 4000, 0)]
    [InlineData("1 Join 10.0.0.1:4000\n", false, 0, 4000)]
    [InlineData("1 Time 0.01\n", false, 0, 0)]
    public void GivenARecordedMatch_WhenItIsReplayed_ThenTheGameHostsOrJoinsAsItDid(
        string text,
        bool isHosting,
        int hostPort,
        int portToJoin)
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(_path, text);

        Assert.Equal(0, App.Run<RecordedGame>(CreateReplayOptions()));

        Assert.Equal(isHosting, Multiplayer.IsHosting);
        Assert.Equal(hostPort, Multiplayer.HostPort);
        Assert.Equal(portToJoin, Multiplayer.HostToJoin.Port);
    }

    [Fact]
    public void GivenARecordedMatch_WhenItIsReplayed_ThenEachPacketIsInItsFrame()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(_path, "1 Packet 10.0.0.1:1 00\n3 Packet 10.0.0.1:1 01\n3 Packet 10.0.0.1:1 02\n4 Time 0.01\n");

        Assert.Equal(0, App.Run<MatchReplayGame>(CreateReplayOptions()));

        Assert.Equal([1, 3, 3], MatchReplayGame.PacketFrames);
        Assert.False(Multiplayer.MatchReplay.IsAlive);
    }

    [Fact]
    public void WhenAGameThatHostsIsRecorded_ThenTheRecordingHasItsMatch()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");

        Assert.Equal(0, App.Run<HostingGame>(CreateRecordOptions()));

        Assert.True(HostingGame.IsMultiplayer);
        Assert.Contains("1 Match ", System.IO.File.ReadAllText(_path), StringComparison.Ordinal);
        Assert.False(Multiplayer.Recording.IsAlive);
        Assert.False(App.IsMultiplayer);
    }

    [Fact]
    public void GivenAMissingReplay_WhenAGameStarts_ThenItFails()
    {
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new AppAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };

        AssertCantStart(appOptions, "couldn't be opened");
    }

    [Fact]
    public void GivenARecordingThatCannotBeCreated_WhenAGameStarts_ThenItFails()
    {
        var path = Path.Combine(_path, "missing", "input.txt");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new AppAutomationOptions
            {
                RecordInput = Encoding.UTF8.GetBytes(path)
            }
        };

        AssertCantStart(appOptions, "couldn't be created");
    }

    private AppOptions CreateRecordOptions()
    {
        return new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = TimeSpan.FromMilliseconds(10),
                FrameCount = 5,
                RecordInput = Encoding.UTF8.GetBytes(_path)
            }
        };
    }

    private AppOptions CreateReplayOptions()
    {
        return new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path)
            }
        };
    }

    private static ErrorCode InitializeGpuAlone()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        return result.IsError ? result.Error.Code : ErrorCode.None;
    }

    private static void AssertCantStart(in AppOptions options, string reason)
    {
        Assert.NotEqual(0, App.Run<UnusedGame>(options));

        Assert.False(App.IsRunning);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The game couldn't start", message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
    }
}
