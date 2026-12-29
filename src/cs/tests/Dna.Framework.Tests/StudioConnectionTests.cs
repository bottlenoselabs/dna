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
        App.SharedState.ImagePath.Destroy();
        App.SharedState.ImagePath = default;
        App.SharedState.ImageStatus = AppImageStatus.None;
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
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void WhenAFrameIsAsked_ThenTheClockIsPausedUnlessItHasToGoOn(
        bool isRecording,
        bool isClient,
        bool isPaused)
    {
        TestGpu.SkipUnlessItDraws();
        SetRecording(isRecording, false);
        Multiplayer.IsClient = isClient;

        Assert.True(StudioConnection.TryObey("capture /a folder/frame.png"u8, ref _clock));

        Assert.Equal(isPaused, _clock.IsPaused);
        Assert.Equal(AppImageStatus.Waiting, App.ImageStatus);
        Assert.Equal("/a folder/frame.png", Utf8Strings.ToString(App.SharedState.ImagePath));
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
    public async Task WhenAFrameIsCaptured_ThenTheGameIsPausedAndTheFrameIsSaved()
    {
        TestGpu.SkipUnlessItDraws();
        SkipWithoutAGpu();
        var folder = Directory.CreateTempSubdirectory("dna captured-");
        var path = Path.Combine(folder.FullName, "frame.png");
        var game = StartGame("--studio");
        await game.StandardInput.WriteAsync($"resume\ncapture {path}\n");

        Assert.Equal("frame saved", await ReadLineAsync(game, "frame "));

        Assert.True(Png.TryReadSize(await System.IO.File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken), out var width, out var height));
        Assert.Equal((16, 16), (width, height));
        await game.StandardInput.WriteAsync("clock\n");
        Assert.Equal("clock paused 0 0", await ReadAnswerAsync(game));
        folder.Delete(true);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task WhenAFrameIsCaptured_ThenTheGameSaysSoOnceAfterItsClock()
    {
        TestGpu.SkipUnlessItDraws();
        SkipWithoutAGpu();
        var folder = Directory.CreateTempSubdirectory("dna captured-");
        var game = StartGame("--studio");

        var request = $"capture {Path.Combine(folder.FullName, "frame.png")}\n";

        await game.StandardInput.WriteAsync(request.AsMemory(), TestContext.Current.CancellationToken);

        Assert.Equal("clock paused 0 0", await ReadNextLineAsync(game));
        Assert.Equal("clock paused 0 0", await ReadNextLineAsync(game));
        Assert.Equal("frame saved", await ReadNextLineAsync(game));
        for (var i = 0; i < 3; i++)
        {
            await game.StandardInput.WriteAsync("clock\n");
            Assert.Equal("clock paused 0 0", await ReadNextLineAsync(game));
        }

        folder.Delete(true);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameThatACapturePaused_WhenStudioIsGone_ThenTheGameGoesOn()
    {
        TestGpu.SkipUnlessItDraws();
        SkipWithoutAGpu();
        var folder = Directory.CreateTempSubdirectory("dna captured-");
        var game = StartGame("--studio");
        await game.StandardInput.WriteAsync($"resume\ncapture {Path.Combine(folder.FullName, "frame.png")}\n");
        Assert.Equal("frame saved", await ReadLineAsync(game, "frame "));

        game.StandardInput.Close();
        await game.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(StudioGame.ExitCode, game.ExitCode);
        folder.Delete(true);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenACaptureThatWaits_WhenAnotherIsAsked_ThenTheGameSaysThatItFailed()
    {
        TestGpu.SkipUnlessItDraws();
        SkipWithoutAGpu();
        var folder = Directory.CreateTempSubdirectory("dna captured-");
        var game = StartGame("--studio");
        var request = $"capture {Path.Combine(folder.FullName, "frame.png")}\n";

        await game.StandardInput.WriteAsync($"resume\n{request}{request}");

        Assert.Equal("frame failed", await ReadLineAsync(game, "frame "));
        game.StandardInput.Close();
        await game.WaitForExitAsync(TestContext.Current.CancellationToken);
        folder.Delete(true);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAFolderThatIsNotThere_WhenAFrameIsCaptured_ThenTheGameSaysThatItFailed()
    {
        TestGpu.SkipUnlessItDraws();
        SkipWithoutAGpu();
        var game = StartGame("--studio");

        await game.StandardInput.WriteAsync("capture /dna-missing/frame.png\n".AsMemory(), TestContext.Current.CancellationToken);

        Assert.Equal("frame failed", await ReadLineAsync(game, "frame "));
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
        var start = new ProcessStartInfo(Environment.ProcessPath!, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[StudioGame.Variable] = "1";
        _game = Process.Start(start)!;
        _game.StandardInput.AutoFlush = true;
        return _game;
    }

    private static Task<string?> ReadAnswerAsync(Process game)
    {
        return ReadLineAsync(game, "clock ");
    }

    private static async Task<string?> ReadNextLineAsync(Process game)
    {
        string? line;
        do
        {
            line = await game.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken);
        }
        while (line is { Length: 0 });

        return line;
    }

    private static async Task<string?> ReadLineAsync(Process game, string start)
    {
        string? line;
        do
        {
            line = await game.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken);
        }
        while (line != null && !line.StartsWith(start, StringComparison.Ordinal));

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
