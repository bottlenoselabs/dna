// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class WithoutProfilerTests
{
    private const string Problem = "The budgets can't be hard, because the game is built without the profiler.";

    [Fact]
    public async Task GivenAGameWithoutTheProfiler_WhenItsBudgetsAreHard_ThenItDoesNotStart()
    {
        var (exitCode, output) = await PlayAsync("--no-gpu", "--hard-budgets");

        Assert.Equal(1, exitCode);
        Assert.Contains(Problem, output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GivenAGameWithoutTheProfiler_WhenItsBudgetsAreSoft_ThenItRuns()
    {
        var (exitCode, output) = await PlayAsync("--no-gpu");

        Assert.Equal(WithoutGpuGame.WithoutGpu, exitCode);
        Assert.DoesNotContain(Problem, output, StringComparison.Ordinal);
    }

    private static async Task<(int ExitCode, string Output)> PlayAsync(params string[] arguments)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment[WithoutProfilerProcess.Variable] = "1";

        using var process = SystemProcess.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errors = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        return (process.ExitCode, await output + await errors);
    }
}
