// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class JobFiberOverflowTests
{
    private const string Variable = "DNA_TESTS_OVERFLOW";

    [Fact]
    public void WhenAJobUsesUpItsFibersStack_ThenTheProgramStops()
    {
        if (Environment.GetEnvironmentVariable(Variable) == null)
        {
            Assert.Skip("It ends the program, so .github/scripts/overflow-test.sh runs it.");
            return;
        }

        Span<byte> spareStack = stackalloc byte[App.SpareStackBytes];
        App.KeepStackForACrash(spareStack);
        App.CatchCrashes();
        Assert.False(Jobs.Initialize(0).IsError);
        var sum = stackalloc int[1];

        Jobs.Schedule(new OverflowingJob { Sum = sum }).Wait();

        Jobs.Shutdown();
    }
}
