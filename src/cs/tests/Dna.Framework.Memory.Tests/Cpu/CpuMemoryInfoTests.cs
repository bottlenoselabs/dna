// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;
using System.Runtime.Versioning;
using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class CpuMemoryInfoTests
{
    [Fact]
    public void WhenTheCpusMemoryIsRead_ThenItIsKnown()
    {
        var cpu = CpuMemoryInfo.Current;

        Assert.True(cpu.TotalRam > 0);
        Assert.InRange(cpu.GetAvailableRam(), 1, cpu.TotalRam);
        Assert.True(BitOperations.IsPow2(cpu.PageSize));
        Assert.True(BitOperations.IsPow2(cpu.CacheLineSize));
    }

    [Fact]
    public void WhenTheCpusCachesAreRead_ThenTheyAreKnown()
    {
        if (TargetPlatform.IsLinux && !File.Exists("/sys/devices/system/cpu/cpu0/cache/index0/size"))
        {
            Assert.Skip("Linux doesn't know this computer's caches");
        }

        var caches = new CpuCacheInfo();

        Assert.True(BitOperations.IsPow2(caches.LineSize));
        Assert.InRange(caches.L1DataSize, 1, caches.L2Size);
    }

    [Theory]
    [InlineData("MemTotal:       16314276 kB\nMemFree:         1093160 kB\nMemAvailable:    9876543 kB\n", "MemAvailable:", 9876543L * 1024)]
    [InlineData("MemTotal:       16314276 kB\nHugepagesize:       2048 kB\n", "Hugepagesize:", 2048L * 1024)]
    [InlineData("MemTotal:       16314276 kB\n", "MemAvailable:", 0L)]
    [InlineData("MemAvailable:   lots kB\n", "MemAvailable:", 0L)]
    [SupportedOSPlatform("linux")]
    public void WhenLinuxMemoryInfoIsRead_ThenItsNumbersAreInBytes(
        string text,
        string key,
        long bytes)
    {
        Assert.Equal(bytes, CpuMemoryInfo.GetLinuxMemoryInfoValue(Encoding.UTF8.GetBytes(text), Encoding.UTF8.GetBytes(key)));
    }
}
