// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuMemoryInfoTests
{
    [Fact]
    public void GivenAMacWithAppleSilicon_WhenItsGpusMemoryIsRead_ThenTheGpuSharesTheMacs()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64, "Only Macs with Apple silicon are known to have unified memory");
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        var gpu = GpuMemoryInfo.Current;
        var isKnown = gpu.IsKnown;
        var isUnified = gpu.IsUnified;
        var budget = gpu.Budget;
        GpuDevice.Shutdown();

        Assert.False(initialized.IsError);
        Assert.True(isKnown);
        Assert.True(isUnified);
        Assert.InRange(budget, 1, CpuMemoryInfo.Current.TotalRam);
    }
}
