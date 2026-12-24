// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public partial struct CpuMemoryInfo : IStringFormattable
{
    private const int DefaultCacheLineSize = 64;
    private const long Megabyte = 1024 * 1024;

    private CpuMemoryInfo(in CpuInfo cpu)
    {
        CacheLineSize = cpu.CacheLineSize > 0 ? cpu.CacheLineSize : DefaultCacheLineSize;
        L1DataCacheSize = cpu.L1DataCacheSize;
        L2CacheSize = cpu.L2CacheSize;
        L3CacheSize = cpu.L3CacheSize;
        if (TargetPlatform.IsWindows)
        {
            PageSize = GetPageSizeOnWindows();
        }
        else if (TargetPlatform.IsUnix)
        {
            PageSize = Unix.GetPageSize();
        }
        else if (TargetPlatform.IsBrowser)
        {
            PageSize = PageSizeInBrowser;
        }

        IsSharedWithGpu = TargetPlatform.IsMacOS && RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
        if (TargetPlatform.IsMacOS)
        {
            TotalRam = CpuInfo.GetSysctlNumber("hw.memsize\0"u8);
        }
        else if (TargetPlatform.IsWindows)
        {
            GetOnWindows();
        }
        else if (TargetPlatform.IsLinux)
        {
            GetOnLinux();
        }
        else if (TargetPlatform.IsBrowser)
        {
            GetInBrowser();
        }
    }

    public static CpuMemoryInfo Current { get; } = new(new CpuInfo(Environment.ProcessorCount));

    public int CacheLineSize { get; }

    public long L1DataCacheSize { get; }

    public long L2CacheSize { get; }

    public long L3CacheSize { get; }

    public int PageSize { get; }

    public long LargePageSize { get; private set; }

    public long TotalRam { get; private set; }

    public bool IsSharedWithGpu { get; }

    public readonly long GetAvailableRam()
    {
        long available = 0;
        if (TargetPlatform.IsMacOS)
        {
            available = GetAvailableRamOnMacOS();
        }
        else if (TargetPlatform.IsWindows)
        {
            available = GetAvailableRamOnWindows();
        }
        else if (TargetPlatform.IsLinux)
        {
            available = GetAvailableRamOnLinux();
        }

        return available > 0 ? Math.Min(available, TotalRam) : TotalRam;
    }

    public static implicit operator StringFormatValue(in CpuMemoryInfo value)
    {
        return StringFormatValue.From(in value);
    }

    [UnscopedRef]
    public readonly StringFormatValue ToStringFormatValue()
    {
        return StringFormatValue.From(in this);
    }

    public readonly int Write(
        Span<byte> destination,
        ReadOnlySpan<byte> format,
        out bool isWhole)
    {
        var template = LargePageSize > 0
            ? "CPU memory: {0} MB of RAM, {1} MB available; pages of {2} KB and large pages of {4} KB; cache lines of {3} bytes"u8
            : "CPU memory: {0} MB of RAM, {1} MB available; pages of {2} KB; cache lines of {3} bytes"u8;
        return Strings.Format(
            destination,
            template,
            5,
            TotalRam / Megabyte,
            GetAvailableRam() / Megabyte,
            PageSize / 1024,
            CacheLineSize,
            LargePageSize / 1024,
            default,
            out isWhole);
    }
}
