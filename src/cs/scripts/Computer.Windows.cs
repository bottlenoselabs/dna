// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Runtime.Versioning;

internal static partial class Computer
{
    private const string Counters = "Win32_PerfFormattedData_Counters_ProcessorInformation";

    [SupportedOSPlatform("windows")]
    private static string ReadNameOnWindows()
    {
        return ReadProperty("Win32_Processor", "Name");
    }

    [SupportedOSPlatform("windows")]
    private static string ReadLoadOnWindows()
    {
        return $"CPU {ReadProperty($"{Counters} -Filter \"Name='_Total'\"", "PercentProcessorTime")}% busy";
    }

    [SupportedOSPlatform("windows")]
    private static Heat ReadHeatOnWindows()
    {
        var limit = ReadProperty($"{Counters} -Filter \"Name='_Total'\"", "PercentPerformanceLimit");
        return int.TryParse(limit, CultureInfo.InvariantCulture, out var percent) && percent != 0
            ? new Heat(percent < 100, $"CPU limited to {percent}% of its speed")
            : _unknownHeat;
    }

    [SupportedOSPlatform("windows")]
    private static string ReadProperty(string source, string name)
    {
        return Read("powershell", "-NoProfile", "-NonInteractive", "-Command", $"(Get-CimInstance {source} | Select-Object -First 1).{name}");
    }
}
