// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class StudioGameViewTests : IDisposable
{
    private const int MostMilliseconds = 30000;
    private const int BytesPerPixel = 4;

    private GpuSharedTextures _textures;
    private SystemProcess? _game;

    public void Dispose()
    {
        if (_game is { HasExited: false })
        {
            _game.Kill();
        }

        _game?.Dispose();
        _textures.Destroy();
        Gpu.Shutdown();
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameShownInStudio_WhenItDraws_ThenStudioHasItsPicture()
    {
        StartGameOrSkip(GpuSharedTextures.Format);

        var index = await ReadFrameAsync(TestContext.Current.CancellationToken);

        var pixels = new byte[StudioTextures.Width * StudioTextures.Height * BytesPerPixel];
        _textures[index].ReadPixels(pixels);
        Assert.All(pixels.Chunk(BytesPerPixel), static pixel => Assert.Equal(StudioGame.PixelColor, pixel));
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task WhenAGameIsShownInStudio_ThenItHasSound()
    {
        StartGameOrSkip(GpuSharedTextures.Format);

        var line = await _game!.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken);

        Assert.Equal(StudioGame.SoundLine, line);
    }

    [Theory(Timeout = MostMilliseconds)]
    [InlineData(false, StudioGame.KeptLine)]
    [InlineData(true, StudioGame.NotKeptLine)]
    public async Task WhenAGameIsShownInStudio_ThenThePlayersDataIsKeptUnlessItIsReplayed(bool isReplayed, string expected)
    {
        var replay = Path.GetTempFileName();
        await System.IO.File.WriteAllTextAsync(replay, "1 KeyDown Space\n", TestContext.Current.CancellationToken);
        StartGameOrSkip(GpuSharedTextures.Format, isReplayed ? ["--replay-input", replay] : []);

        var line = await ReadLineAsync("player data ", TestContext.Current.CancellationToken);

        System.IO.File.Delete(replay);
        Assert.Equal(expected, line);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenStudioKeepsEveryTexture_WhenOneIsGivenBack_ThenOnlyThatOneIsDrawnInAgain()
    {
        StartGameOrSkip(GpuSharedTextures.Format);
        var indexes = new List<int>();
        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            indexes.Add(await ReadFrameAsync(TestContext.Current.CancellationToken));
        }

        await _game!.StandardInput.WriteAsync("clock\n");
        var lineWithoutAFreeTexture = await ReadLineAsync(TestContext.Current.CancellationToken);
        await _game.StandardInput.WriteAsync("free 9\nfree\nfree 2\n");
        var index = await ReadFrameAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Enumerable.Range(0, GpuSharedTextures.Count), indexes.Order());
        Assert.StartsWith("clock ", lineWithoutAFreeTexture, StringComparison.Ordinal);
        Assert.Equal(2, index);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameShownInStudio_WhenStudioIsGone_ThenTheGameEnds()
    {
        StartGameOrSkip(GpuSharedTextures.Format);
        _ = await ReadFrameAsync(TestContext.Current.CancellationToken);

        _game!.StandardInput.Close();
        await _game.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(StudioGame.ExitCode, _game.ExitCode);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameShownInStudio_WhenKeysAreSent_ThenItGetsThemAndSaysWhetherItWantsText()
    {
        StartGameOrSkip(GpuSharedTextures.Format);

        await _game!.StandardInput.WriteAsync("1 KeyDown T 3 4\n");
        var firstKey = await ReadLineAsync("key ", TestContext.Current.CancellationToken);
        var typing = await ReadLineAsync("typing ", TestContext.Current.CancellationToken);
        await _game.StandardInput.WriteAsync("1 KeyDown W 5 6\n");
        var secondKey = await ReadLineAsync("key ", TestContext.Current.CancellationToken);
        var typingAfter = await ReadLineAsync("typing ", TestContext.Current.CancellationToken);

        Assert.Equal(("key T 3 4", "typing 1"), (firstKey, typing));
        Assert.Equal(("key W 5 6", "typing 0"), (secondKey, typingAfter));
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameThatWantsText_WhenItsClockIsAskedTwice_ThenItSaysOnlyOnceThatItDoes()
    {
        StartGameOrSkip(GpuSharedTextures.Format);
        await _game!.StandardInput.WriteAsync("1 KeyDown T 3 4\n");
        _ = await ReadLineAsync("typing ", TestContext.Current.CancellationToken);

        await _game.StandardInput.WriteAsync("clock\nstep\nstep\nstep\n");
        var rest = await _game.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.Contains("clock ", rest, StringComparison.Ordinal);
        Assert.DoesNotContain("typing ", rest, StringComparison.Ordinal);
    }

    [Fact(Timeout = MostMilliseconds)]
    public async Task GivenAGameWithAnotherFormat_WhenItIsShownInStudio_ThenItEndsWithoutAFrame()
    {
        StartGameOrSkip(GpuPixelFormat.Rgba8Srgb);

        var output = await _game!.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await _game.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("frame ", output, StringComparison.Ordinal);
        Assert.Equal(1, _game.ExitCode);
    }

    private void StartGameOrSkip(GpuPixelFormat format, params string[] arguments)
    {
        _textures = StudioTextures.CreateOrSkip();
        var start = new ProcessStartInfo(Environment.ProcessPath!, ["--studio", "--studio-view", .. arguments])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[StudioGame.Variable] = format.ToString();
        _game = SystemProcess.Start(start)!;
        GpuSharedTextures.StopLending();
        _game.StandardInput.AutoFlush = true;
    }

    private async Task<int> ReadFrameAsync(CancellationToken cancellationToken)
    {
        var line = await ReadLineAsync(cancellationToken);
        Assert.StartsWith("frame ", line, StringComparison.Ordinal);
        return int.Parse(line["frame ".Length..], CultureInfo.InvariantCulture);
    }

    private async Task<string> ReadLineAsync(string start, CancellationToken cancellationToken)
    {
        string? line;
        do
        {
            line = await _game!.StandardOutput.ReadLineAsync(cancellationToken);
            Assert.NotNull(line);
        }
        while (!line.StartsWith(start, StringComparison.Ordinal));

        return line;
    }

    private async Task<string> ReadLineAsync(CancellationToken cancellationToken)
    {
        string? line;
        do
        {
            line = await _game!.StandardOutput.ReadLineAsync(cancellationToken);
            Assert.NotNull(line);
        }
        while (!line.StartsWith("frame ", StringComparison.Ordinal) && !line.StartsWith("clock ", StringComparison.Ordinal));

        return line;
    }
}
