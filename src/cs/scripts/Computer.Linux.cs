// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Runtime.Versioning;

internal static partial class Computer
{
    private static long _slowedCount;

    [SupportedOSPlatform("linux")]
    private static string ReadNameOnLinux()
    {
        var line = File.ReadLines("/proc/cpuinfo").FirstOrDefault(line => line.StartsWith("model name", StringComparison.Ordinal));
        return line == null ? "Unknown CPU" : line.Split(':', 2)[1].Trim();
    }

    [SupportedOSPlatform("linux")]
    private static string ReadLoadOnLinux()
    {
        return $"load average {File.ReadAllText("/proc/loadavg").Split(' ')[0]}";
    }

    [SupportedOSPlatform("linux")]
    private static Heat ReadHeatOnLinux()
    {
        var paths = Directory.GetDirectories("/sys/devices/system/cpu", "cpu*")
            .Select(folder => Path.Combine(folder, "thermal_throttle", "core_throttle_count"))
            .Where(File.Exists)
            .ToArray();
        if (paths.Length == 0)
        {
            return _unknownHeat;
        }

        var count = paths.Sum(path => long.Parse(File.ReadAllText(path), CultureInfo.InvariantCulture));
        var newCount = count - _slowedCount;
        _slowedCount = count;
        return new Heat(newCount != 0, $"slowed by heat {newCount} times");
    }
}
