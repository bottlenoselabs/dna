// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class AppCrashTests
{
    [Theory]
    [InlineData(nameof(CrashProcess.FailACheck), "This check fails on purpose.")]
    [InlineData(nameof(CrashProcess.InitializeTheGpuInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.ShutDownTheGpuInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.MakeATextureInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.DestroyAGamesTextureInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.ReadAGamesTextureInALibrary), "Only the game can use the GPU: a plugin's library can only read the size of a GpuTexture.")]
    [InlineData(nameof(CrashProcess.ShareTooLargeAState), "The states that DNA's modules share with plugins need more memory than the shared registry has for them.")]
    public async Task ACrashEndsTheGameAndSaysWhyAndWhere(string crash, string message)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[CrashProcess.Variable] = crash;
        using var process = Process.Start(start)!;

        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errors = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        _ = await output;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.NotEqual(0, process.ExitCode);
        Assert.Contains("crit: " + message, errors.Split('\n'));
        Assert.Contains(crash, errors, StringComparison.Ordinal);
    }
}
