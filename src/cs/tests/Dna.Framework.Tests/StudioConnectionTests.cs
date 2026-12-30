// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StudioConnectionTests : IDisposable
{
    private const int MostMilliseconds = 30000;

    private GameClock _clock = new(60);
    private SystemProcess? _game;

    public StudioConnectionTests()
    {
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        StopGame();
        StudioConnection.Shutdown();
        SetRecording(false, false);
        Multiplayer.IsClient = false;
        Input.Shutdown();
    }

    [Theory]
    [InlineData(InputEventType.KeyDown)]
    [InlineData(InputEventType.MouseButtonDown)]
    [InlineData(InputEventType.MouseMove)]
    [InlineData(InputEventType.MouseWheel)]
    [InlineData(InputEventType.Text)]
    [InlineData(InputEventType.TextCommand)]
    public void WhenStudioSendsAnEvent_ThenTheGameGetsTheSameOne(InputEventType type)
    {
        Assert.False(Input.Initialize().IsError);
        var sent = new InputEvent
        {
            Type = type,
            Key = type == InputEventType.KeyDown ? Key.W : Key.None,
            MouseButton = type == InputEventType.MouseButtonDown ? MouseButton.Right : MouseButton.None,
            MousePosition = new Vector2(12.5f, 7),
            MouseMovement = type == InputEventType.MouseMove ? new Vector2(-3, 0.25f) : Vector2.Zero,
            MouseWheel = type == InputEventType.MouseWheel ? new Vector2(0, -1.5f) : Vector2.Zero,
            Character = type == InputEventType.Text ? 'é' : 0,
            TextCommand = type == InputEventType.TextCommand ? InputTextCommand.Copy : InputTextCommand.None
        };

        Assert.True(StudioConnection.TryObeyNow(GetRequest(sent).AsSpan()));

        Assert.Equal([sent], TakeEvents());
    }

    [Fact]
    public void WhenStudioSendsAnyKeyOrMouseButton_ThenTheGameGetsIt()
    {
        Assert.False(Input.Initialize().IsError);
        var keys = Enum.GetValues<Key>().Where(static key => key != Key.None);
        var buttons = Enum.GetValues<MouseButton>().Where(static button => button != MouseButton.None);
        InputEvent[] sent =
        [
            .. keys.Select(static key => new InputEvent
            {
                Type = InputEventType.KeyDown,
                Key = key
            }),
            .. buttons.Select(static button => new InputEvent
            {
                Type = InputEventType.MouseButtonDown,
                MouseButton = button
            })
        ];

        var received = new List<InputEvent>();
        foreach (var inputEvent in sent)
        {
            Assert.True(StudioConnection.TryObeyNow(GetRequest(inputEvent).AsSpan()));
            received.AddRange(TakeEvents());
        }

        Assert.Equal(sent, received);
    }

    [Fact]
    public void GivenHeldButtons_WhenStudioTakesControlBack_ThenTheGameLetsGoOfThem()
    {
        Assert.False(Input.Initialize().IsError);
        Input.SetKey(Key.W, true);
        Input.SetMouseButton(MouseButton.Left, true);
        _ = TakeEvents();

        Assert.True(StudioConnection.TryObeyNow("release"u8));

        Assert.Equal([InputEventType.KeyUp, InputEventType.MouseButtonUp], TakeEvents().Select(static inputEvent => inputEvent.Type));
    }

    [Theory]
    [InlineData("clock")]
    [InlineData("pause")]
    [InlineData("")]
    [InlineData("1 KeyDown Nothing")]
    [InlineData("1 Time 0.5")]
    public void WhenALineIsNoEvent_ThenItIsLeftForTheClock(string request)
    {
        Assert.False(Input.Initialize().IsError);

        Assert.False(StudioConnection.TryObeyNow(System.Text.Encoding.UTF8.GetBytes(request).AsSpan()));

        Assert.Empty(TakeEvents());
    }

    [Fact]
    public void WhenAPauseIsAsked_ThenTheClockIsPaused()
    {
        Assert.True(StudioConnection.TryObey("pause"u8, ref _clock));

        Assert.True(_clock.IsPaused);
        Assert.Equal("\nclock paused 0 0\n", GetAnswer());
    }

    [Fact]
    public void GivenAPausedClock_WhenAResumeIsAsked_ThenItRuns()
    {
        _clock.IsPaused = true;

        Assert.True(StudioConnection.TryObey("resume"u8, ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.Equal("\nclock playing 0 0\n", GetAnswer());
    }

    [Fact]
    public void WhenAStepIsAsked_ThenTheClockIsPausedAfterOneStep()
    {
        Assert.True(StudioConnection.TryObey("step"u8, ref _clock));

        Assert.True(_clock.TryStep());
        Assert.False(_clock.TryStep());
        Assert.Equal("\nclock paused 1 16\n", GetAnswer());
    }

    [Fact]
    public void WhenTheClockIsAsked_ThenItIsAnsweredAndDoesNotChange()
    {
        _clock.GoTo(3705);

        Assert.True(StudioConnection.TryObey("clock"u8, ref _clock));

        Assert.Equal("\nclock playing 3705 61750\n", GetAnswer());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Pause")]
    [InlineData("pause now")]
    public void WhenSomethingUnknownIsAsked_ThenItIsNotAnswered(string request)
    {
        Assert.False(StudioConnection.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
    }

    [Theory]
    [InlineData("pause", false, "recording")]
    [InlineData("step", false, "recording")]
    [InlineData("pause", true, "replaying")]
    [InlineData("step", true, "replaying")]
    public void GivenARecordingOrAReplay_WhenAPauseOrAStepIsAsked_ThenTheClockGoesOn(
        string request,
        bool isReplaying,
        string state)
    {
        SetRecording(true, isReplaying);

        Assert.True(StudioConnection.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.False(_clock.TryStep());
        Assert.Equal($"\nclock {state} 0 0\n", GetAnswer());
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("step")]
    public void GivenAClient_WhenAPauseOrAStepIsAsked_ThenTheClockGoesOn(string request)
    {
        Multiplayer.IsClient = true;

        Assert.True(StudioConnection.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.False(_clock.TryStep());
        Assert.Equal("\nclock playing 0 0\n", GetAnswer());
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameThatStudioPaused_WhenStudioIsGone_ThenTheGameGoesOn()
    {
        SkipWithoutAGpu();
        var game = StartGame("--studio");
        await game.StandardInput.WriteAsync("resume\npause\n");
        Assert.Equal("clock paused 0 0", await ReadAnswerAsync(game));
        await game.StandardInput.WriteAsync("step\n");
        Assert.Equal("clock paused 0 0", await ReadAnswerAsync(game));
        await game.StandardInput.WriteAsync("clock\n");
        Assert.Equal("clock paused 1 16", await ReadAnswerAsync(game));

        game.StandardInput.Close();
        await game.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(StudioGame.ExitCode, game.ExitCode);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameInAWindowOfItsOwn_WhenStudioSendsManyKeys_ThenItGetsThemInOneFrameAndSaysNothingOfText()
    {
        SkipWithoutAGpu();
        var game = StartGame("--studio");

        await game.StandardInput.WriteAsync("1 KeyDown A 0 0\n1 KeyDown B 0 0\n1 KeyDown C 0 0\n1 KeyDown D 0 0\n1 KeyDown T 0 0\nresume\n");
        var output = await game.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.Contains("count 5", output, StringComparison.Ordinal);
        Assert.DoesNotContain("typing", output, StringComparison.Ordinal);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameThatStudioDidNotStart_WhenItsInputHasARequest_ThenItIsNotAnswered()
    {
        SkipWithoutAGpu();
        var game = StartGame("--frame-count", "3");
        await game.StandardInput.WriteAsync("clock\n");

        var output = await game.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await game.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("clock", output, StringComparison.Ordinal);
        Assert.Equal(StudioGame.ExitCode, game.ExitCode);
    }

    [Theory(Timeout = MostMilliseconds)]
    [InlineData(true, "--studio")]
    [InlineData(false, "--frame-count", "3")]
    public async Task WhenAnAssetIsReloaded_ThenOnlyAGameThatStudioStartedTellsIt(bool isTold, params string[] arguments)
    {
        SkipWithoutAGpu();
        var game = StartGame(arguments);
        await game.StandardInput.WriteAsync("resume\n");

        var output = await game.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);

        var reloads = output.Split('\n').Where(static line => line.StartsWith("reload", StringComparison.Ordinal));
        string[] expected = isTold ? [StudioGame.ReloadLine] : [];
        Assert.Equal(expected, reloads);
    }

    [Fact]
    public void GivenAGameThatStudioStarted_WhenItsConnectionIsShutDown_ThenReloadsAreNoLongerTold()
    {
        StudioConnection.Initialize(true);
        Assert.True(Assets.IsStudioTold);

        StudioConnection.Shutdown();

        Assert.False(Assets.IsStudioTold);
    }

    private void StopGame()
    {
        if (_game is { HasExited: false })
        {
            _game.Kill();
        }

        _game?.Dispose();
    }

    private SystemProcess StartGame(params string[] arguments)
    {
        string[] withoutAGpu = GpuDevice.Api == GpuApi.None ? ["--no-gpu"] : [];
        var start = new ProcessStartInfo(Environment.ProcessPath!, [.. arguments, .. withoutAGpu])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[StudioGame.Variable] = GpuSharedTextures.Format.ToString();
        _game = SystemProcess.Start(start)!;
        _game.StandardInput.AutoFlush = true;
        return _game;
    }

    private static async Task<string?> ReadAnswerAsync(SystemProcess game)
    {
        string? line;
        do
        {
            line = await game.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken);
        }
        while (line != null && !line.StartsWith("clock ", StringComparison.Ordinal));

        return line;
    }

    private static void SkipWithoutAGpu()
    {
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        Assert.SkipWhen(result.IsError && result.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
    }

    private static void SetRecording(bool isRecordingOrReplaying, bool isReplaying)
    {
        App.SharedState.IsRecordingOrReplaying = isRecordingOrReplaying;
        App.SharedState.IsReplaying = isReplaying;
    }

    private static byte[] GetRequest(in InputEvent inputEvent)
    {
        var request = StringBounded.Create(Memory.Allocator, StudioConnection.MaximumEventBytes);
        StudioConnection.WriteEvent(inputEvent, request);
        var line = request.AsUtf8().TrimEnd((byte)'\n').ToArray();
        request.Destroy();
        return line;
    }

    private static List<InputEvent> TakeEvents()
    {
        Input.BeginFrame();
        var events = new List<InputEvent>();
        while (Input.PollEvent(out var inputEvent))
        {
            events.Add(inputEvent);
        }

        return events;
    }

    private string GetAnswer()
    {
        var answer = StringBounded.Create(Memory.Allocator, 128);
        StudioConnection.WriteAnswer(answer, _clock);
        var text = Utf8Strings.ToString(answer);
        answer.Destroy();
        return text;
    }
}
