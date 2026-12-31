// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class WithoutGpuTests
{
    [Fact]
    public async Task WhenAGameIsStartedWithoutAGpu_ThenItsGpuIsNone()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, ["--no-gpu"]) { UseShellExecute = false };
        start.Environment[WithoutGpuProcess.Variable] = "1";

        using var process = SystemProcess.Start(start)!;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(WithoutGpuGame.WithoutGpu, process.ExitCode);
    }
}
