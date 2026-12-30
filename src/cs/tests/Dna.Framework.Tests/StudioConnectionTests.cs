// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using Process = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StudioConnectionTests : IDisposable
{
    private const int MostMilliseconds = 30000;

    private GameClock _clock = new(60);
    private Process? _game;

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

    private void StopGame()
    {
        if (_game is { HasExited: false })
        {
            _game.Kill();
        }

        _game?.Dispose();
    }

    private Process StartGame(params string[] arguments)
    {
        string[] withoutAGpu = GpuDevice.Api == GpuApi.None ? ["--no-gpu"] : [];
        var start = new ProcessStartInfo(Environment.ProcessPath!, [.. arguments, .. withoutAGpu])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[StudioGame.Variable] = GpuSharedTextures.Format.ToString();
        _game = Process.Start(start)!;
        _game.StandardInput.AutoFlush = true;
        return _game;
    }

    private static async Task<string?> ReadAnswerAsync(Process game)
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

    private string GetAnswer()
    {
        var answer = StringBounded.Create(Memory.Allocator, 128);
        StudioConnection.WriteAnswer(answer, _clock);
        var text = Utf8Strings.ToString(answer);
        answer.Destroy();
        return text;
    }
}
