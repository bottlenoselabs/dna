// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FailedCheckTests
{
    [Fact]
    public async Task AFailedCheckEndsTheGameAndSaysWhere()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.Environment[FailedCheckProcess.Variable] = "1";
        using var process = Process.Start(start)!;

        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errors = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        _ = await output;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.NotEqual(0, process.ExitCode);
        Assert.Contains("critical: " + FailedCheckProcess.Message, errors, StringComparison.Ordinal);
        Assert.Contains(nameof(FailedCheckProcess.FailACheckIfAsked), errors, StringComparison.Ordinal);
    }
}
