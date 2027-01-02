// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StudioGameTests : IDisposable
{
    private const int MostMilliseconds = 30000;

    private SystemProcess? _game;

    public void Dispose()
    {
        if (_game is { HasExited: false })
        {
            _game.Kill();
        }

        _game?.Dispose();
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

    [Theory(Timeout = MostMilliseconds)]
    [InlineData("show\nstep\n", true)]
    [InlineData("show\nresume\n", false)]
    public async Task GivenAPausedGame_WhenStudioAsksToShowAnEntity_ThenItIsShownOnlyIfTheGameStaysPaused(string requests, bool isShown)
    {
        SkipWithoutAGpu();
        var game = StartGame("--studio");

        await game.StandardInput.WriteAsync(requests);
        _ = await ReadAnswerAsync(game);
        game.StandardInput.Close();
        var output = await game.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.Equal(isShown, output.Contains(StudioGame.ShownLine, StringComparison.Ordinal));
    }

    private SystemProcess StartGame(params string[] arguments)
    {
        string[] withoutAGpu = Gpu.Api == GpuApi.None ? ["--no-gpu"] : [];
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
        var result = Gpu.Initialize(default);
        Gpu.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        Assert.SkipWhen(result.IsError && result.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
    }
}
