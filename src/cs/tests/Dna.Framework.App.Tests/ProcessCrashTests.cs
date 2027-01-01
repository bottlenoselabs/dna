// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ProcessCrashTests
{
    [Theory]
    [InlineData(nameof(CrashProcess.FailACheck), "This check fails on purpose.")]
    [InlineData(nameof(CrashProcess.InitializeTheGpuInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.ShutDownTheGpuInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.MakeATextureInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.DestroyAGamesTextureInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.ReadAGamesTextureInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.ShareTooLargeAState), "The states that DNA's modules share with plugins need more memory than the shared registry has for them.")]
    public async Task WhenAGameCrashes_ThenItEndsAndSaysWhyAndWhere(string crash, string message)
    {
        var (errors, _) = await CrashAsync(crash);

        Assert.Contains("crit: " + message, errors.Split('\n'));
        Assert.Contains(crash, errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GivenAGameWithALog_WhenACheckFails_ThenTheFailureIsTheLogsLastLine()
    {
        var (_, processId) = await CrashAsync(nameof(CrashProcess.FailACheckWithALog));

        var data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        var folder = Path.Combine(data, CrashProcess.GetGameId(processId));
        var day = Assert.Single(Directory.GetDirectories(Path.Combine(folder, "logs")));
        var lines = await System.IO.File.ReadAllLinesAsync(Assert.Single(Directory.GetFiles(day)), TestContext.Current.CancellationToken);
        Directory.Delete(folder, true);
        Assert.Equal(3, lines.Length);
        Assert.EndsWith(" fail: The last line.", lines[1], StringComparison.Ordinal);
        Assert.Equal("crit: This check fails with a log.", lines[2]);
    }

    [Theory]
    [InlineData("input.txt")]
    [InlineData("input.recording")]
    public async Task GivenAGameThatIsRecorded_WhenACheckFails_ThenTheRecordingHasThatFrame(string name)
    {
        var folder = Directory.CreateTempSubdirectory("dna-crash-").FullName;
        var path = Path.Combine(folder, name);
        var textPath = Path.Combine(folder, "converted.txt");

        var (errors, _) = await CrashAsync(
            nameof(CrashProcess.FailACheckInAGame),
            "--no-gpu",
            "--record-input",
            path);

        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(path), Encoding.UTF8.GetBytes(textPath));
        Assert.False(converted.IsError);
        var lines = await System.IO.File.ReadAllLinesAsync(textPath, TestContext.Current.CancellationToken);
        Directory.Delete(folder, true);
        Assert.Contains("crit: This game fails a check on purpose.", errors.Split('\n'));
        Assert.Equal(["3 Time 0.01", "3 MouseWheel 0 1"], lines.Where(static line => line.StartsWith("3 ", StringComparison.Ordinal)));
    }

    private static async Task<(string Errors, int ProcessId)> CrashAsync(string crash, params string[] arguments)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, arguments)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[CrashProcess.Variable] = crash;
        using var process = SystemProcess.Start(start)!;

        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errors = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        _ = await output;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.NotEqual(0, process.ExitCode);
        return (errors, process.Id);
    }
}
