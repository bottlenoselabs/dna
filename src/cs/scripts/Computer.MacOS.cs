// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

internal static partial class Computer
{
    [SupportedOSPlatform("macos")]
    private static string ReadNameOnMacOS()
    {
        return Read("sysctl", "-n", "machdep.cpu.brand_string");
    }

    [SupportedOSPlatform("macos")]
    private static string ReadLoadOnMacOS()
    {
        return $"load average {Read("sysctl", "-n", "vm.loadavg").Split(' ')[1]}";
    }

    [SupportedOSPlatform("macos")]
    private static Heat ReadHeatOnMacOS()
    {
        var level = Read("notifyutil", "-g", "com.apple.system.thermalpressurelevel").Split(' ')[^1];
        return new Heat(level != "0", $"thermal level {level}");
    }
}
