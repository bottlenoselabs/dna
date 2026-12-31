// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class JobFiberCrashTests
{
    private const string Variable = "DNA_TESTS_FIBER_CRASH";

    [Fact]
    public void WhenAJobCrashesOnItsFiber_ThenTheProgramStops()
    {
        var crash = Environment.GetEnvironmentVariable(Variable);
        if (crash == null)
        {
            Assert.Skip("It ends the program, so .github/scripts/fiber-crash-test.sh runs it.");
            return;
        }

        Span<byte> spareStack = stackalloc byte[Process.SpareStackBytes];
        Process.KeepStackForACrash(spareStack);
        Process.CatchCrashes();
        Assert.False(Jobs.Initialize(0).IsError);
        var sum = stackalloc int[1];
        var job = new CrashingJob
        {
            Sum = sum,
            BytesPerCall = crash switch
            {
                "stack" => 1024,
                "large-stack" => 128 * 1024,
                _ => 0
            }
        };

        Jobs.Schedule(job).Wait();

        Jobs.Shutdown();
    }
}
