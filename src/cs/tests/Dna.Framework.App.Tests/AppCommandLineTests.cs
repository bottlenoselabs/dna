// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class AppCommandLineTests
{
    [Fact]
    public void WhenAnEmptyCommandLineIsRead_ThenNothingIsChanged()
    {
        var result = AppCommandLine.Read(default, out var commandLine);

        Assert.False(result.IsError);
        Assert.False(commandLine.IsWithoutWindow);
        Assert.False(commandLine.IsWithoutGpu);
        Assert.False(commandLine.HasFrameTime);
        Assert.False(commandLine.HasFrameCount);
        Assert.Null(commandLine.WorkerThreadCount);
        Assert.False(commandLine.AreBudgetsHard);
        Assert.False(commandLine.IsSafeMode);
        Assert.False(commandLine.IsCrashed);
        Assert.False(commandLine.IsStartedByStudio);
        Assert.False(commandLine.IsShownInStudio);
        Assert.True(commandLine.UnknownArgument.IsEmpty);
    }

    [Fact]
    public void WhenTheCommandLineAsksForNoGpu_ThenItHasItAndTheOtherOptions()
    {
        var result = AppCommandLine.Read(ToArguments("--no-gpu", "--no-window"), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.IsWithoutGpu);
        Assert.True(commandLine.IsWithoutWindow);
    }

    [Fact]
    public void WhenTheCommandLineSaysThatDnaStudioStartedTheGame_ThenItHasItAndTheOtherOptions()
    {
        var result = AppCommandLine.Read(ToArguments("--studio", "--no-window"), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.IsStartedByStudio);
        Assert.True(commandLine.IsWithoutWindow);
    }

    [Fact]
    public void WhenTheCommandLineSaysThatDnaStudioShowsTheGame_ThenItHasItAndTheOtherOptions()
    {
        var result = AppCommandLine.Read(ToArguments("--studio-view", "--studio"), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.IsShownInStudio);
        Assert.True(commandLine.IsStartedByStudio);
    }

    [Fact]
    public void WhenTheCommandLineAsksForHardBudgets_ThenTheBudgetsAreHard()
    {
        var result = AppCommandLine.Read(ToArguments("--no-window", "--hard-budgets"), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.AreBudgetsHard);
    }

    [Fact]
    public void WhenTheCommandLineAsksForSafeMode_ThenItHasItAndTheOtherOptions()
    {
        var result = AppCommandLine.Read(ToArguments("--safe-mode", "--dna-crashed", "--frame-count", "60"), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.IsSafeMode);
        Assert.True(commandLine.IsCrashed);
        Assert.Equal(60, commandLine.FrameCount);
    }

    [Theory]
    [InlineData("--frame-count 600 --frame-time 0.5 --no-window")]
    [InlineData("--no-window --frame-time=0.5 --frame-count=600")]
    public void WhenTheCommandLineChoosesTheFramesAndNoWindow_ThenItHasThem(string arguments)
    {
        var result = AppCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.UnknownArgument.IsEmpty);
        Assert.True(commandLine.IsWithoutWindow);
        Assert.True(commandLine.HasFrameCount);
        Assert.Equal(600, commandLine.FrameCount);
        Assert.True(commandLine.HasFrameTime);
        Assert.Equal(TimeSpan.FromSeconds(0.5), commandLine.FrameTime);
    }

    [Theory]
    [InlineData("--host", MultiplayerSession.DefaultPort)]
    [InlineData("--host --no-window", MultiplayerSession.DefaultPort)]
    [InlineData("--host 4000 --no-window", 4000)]
    [InlineData("--host=4000 --no-window", 4000)]
    public void WhenTheCommandLineAsksToHost_ThenItHasThePort(string arguments, int port)
    {
        var result = AppCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.Match.IsHosting);
        Assert.Equal(port, commandLine.Match.HostPort);
        Assert.Equal(arguments.Contains("--no-window", StringComparison.Ordinal), commandLine.IsWithoutWindow);
    }

    [Theory]
    [InlineData("--join 192.168.1.20", MultiplayerSession.DefaultPort)]
    [InlineData("--join=192.168.1.20:4000", 4000)]
    public void WhenTheCommandLineAsksToJoin_ThenItHasTheHostsAddress(string arguments, int port)
    {
        var result = AppCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.False(commandLine.Match.IsHosting);
        Assert.Equal(port, commandLine.Match.HostToJoin.Port);
    }

    [Theory]
    [InlineData("--network-delay 100", 100)]
    [InlineData("--network-delay=400", 400)]
    [InlineData("--network-delay 0", 0)]
    [InlineData("--no-window", 0)]
    public void WhenTheCommandLineDelaysPackets_ThenItHasTheMilliseconds(string arguments, int milliseconds)
    {
        var result = AppCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), commandLine.Match.NetworkDelay);
    }

    [Theory]
    [InlineData("--worker-thread-count 0", 0)]
    [InlineData("--worker-thread-count=3", 3)]
    [InlineData("--worker-thread-count 63", 63)]
    public void WhenTheCommandLineChoosesTheWorkers_ThenItHasTheirCount(string arguments, int count)
    {
        var result = AppCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.UnknownArgument.IsEmpty);
        Assert.Equal(count, commandLine.WorkerThreadCount);
    }

    [Fact]
    public void WhenTheCommandLineAsksToHostAndToJoin_ThenItIsAnError()
    {
        var result = AppCommandLine.Read(ToArguments("--host", "--join", "192.168.1.20"), out _);

        Assert.Equal(ErrorCode.NotSupported, result.Error.Code);
    }

    [Fact]
    public void WhenTheCommandLineChoosesFilesToRecordAndReplayInput_ThenItHasThem()
    {
        var result = AppCommandLine.Read(ToArguments("--record-input", "out.txt", "--replay-input=in put.txt"), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal("out.txt", Encoding.UTF8.GetString(commandLine.RecordInput.AsUtf8()));
        Assert.Equal("in put.txt", Encoding.UTF8.GetString(commandLine.ReplayInput.AsUtf8()));
    }

    [Fact]
    public void WhenTheCommandLineChoosesAFolderAndAnIntervalForImages_ThenItHasThem()
    {
        var result = AppCommandLine.Read(ToArguments("--image-folder", "out/images", "--image-interval=60"), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal("out/images", Encoding.UTF8.GetString(commandLine.ImageFolder.AsUtf8()));
        Assert.True(commandLine.HasImageInterval);
        Assert.Equal(60, commandLine.ImageInterval);
    }

    [Fact]
    public void WhenTheCommandLineChoosesAWorldFile_ThenItHasItsPath()
    {
        var result = AppCommandLine.Read(ToArguments("--world-file", "out/world.txt"), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal("out/world.txt", Encoding.UTF8.GetString(commandLine.WorldFile.AsUtf8()));
    }

    [Theory]
    [InlineData("0.0166667", 166667)]
    [InlineData(".25", 2500000)]
    [InlineData("2", 20000000)]
    [InlineData("1.", 10000000)]
    [InlineData("0", 0)]
    [InlineData("0.123456789", 1234567)]
    public void WhenAFrameTimeIsRead_ThenItIsANumberOfSeconds(string value, long ticks)
    {
        var result = AppCommandLine.Read(ToArguments("--frame-time", value), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal(ticks, commandLine.FrameTime.Ticks);
    }

    [Theory]
    [InlineData("--frame-count")]
    [InlineData("--frame-count", "")]
    [InlineData("--frame-count", "-1")]
    [InlineData("--frame-count", "+1")]
    [InlineData("--frame-count", "ten")]
    [InlineData("--frame-count", "1.5")]
    [InlineData("--frame-count", "99999999999999999999")]
    [InlineData("--frame-count=")]
    [InlineData("--frame-time")]
    [InlineData("--frame-time", ".")]
    [InlineData("--frame-time", "-0.5")]
    [InlineData("--frame-time", "1e3")]
    [InlineData("--frame-time", "1.2.3")]
    [InlineData("--frame-time", "99999999999999")]
    [InlineData("--record-input")]
    [InlineData("--record-input=")]
    [InlineData("--replay-input", "")]
    [InlineData("--world-file")]
    [InlineData("--world-file=")]
    [InlineData("--image-folder")]
    [InlineData("--image-folder=")]
    [InlineData("--image-interval", "0")]
    [InlineData("--image-interval", "-60")]
    [InlineData("--image-interval", "often")]
    [InlineData("--host", "0")]
    [InlineData("--host", "65536")]
    [InlineData("--host=")]
    [InlineData("--join")]
    [InlineData("--join", "computer")]
    [InlineData("--network-delay")]
    [InlineData("--network-delay", "-1")]
    [InlineData("--network-delay", "401")]
    [InlineData("--network-delay", "0.1")]
    [InlineData("--worker-thread-count")]
    [InlineData("--worker-thread-count", "-1")]
    [InlineData("--worker-thread-count", "64")]
    [InlineData("--worker-thread-count", "all")]
    public void WhenAnArgumentsValueIsMissingOrWrong_ThenItIsAnError(params string[] arguments)
    {
        var result = AppCommandLine.Read(ToArguments(arguments), out _);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.NotParsed, result.Error.Code);
    }

    [Theory]
    [InlineData("--frame-cuont 600 --no-window", "--frame-cuont")]
    [InlineData("--no-window --frame-cuont=600", "--frame-cuont=600")]
    [InlineData("--no-window 600", "600")]
    [InlineData("--no-window=false", "--no-window=false")]
    [InlineData("--No-Window --no-windows", "--No-Window")]
    public void WhenAnArgumentIsNotAnOption_ThenTheFirstOneIsKept(string arguments, string expected)
    {
        var result = AppCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal(expected, Encoding.UTF8.GetString(commandLine.UnknownArgument.AsUtf8()));
    }

    [Fact]
    public async Task WhenAGameIsStartedWithAMistypedOption_ThenItStopsWithAnErrorThatNamesIt()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, ["--no-gpu", "--frame-cuont", "600"])
        {
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.Environment[WithoutGpuProcess.Variable] = "1";

        using var process = SystemProcess.Start(start)!;
        var log = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, process.ExitCode);
        Assert.Contains("'--frame-cuont'", log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhenAGameIsStartedWithAWorkerThreadCount_ThenItHasThatManyWorkerThreads()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, ["--no-gpu", "--worker-thread-count", "2"])
        {
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.Environment[WithoutGpuProcess.Variable] = "1";

        using var process = SystemProcess.Start(start)!;
        var log = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(WithoutGpuGame.WithoutGpu, process.ExitCode);
        Assert.Contains("The game has 2 worker threads.", log, StringComparison.Ordinal);
    }

    private static byte[] ToArguments(params string[] arguments)
    {
        return Encoding.UTF8.GetBytes(string.Concat(arguments.Select(static argument => argument + "\0")));
    }
}
