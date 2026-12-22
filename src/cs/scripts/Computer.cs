// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

internal static partial class Computer
{
    private static readonly Heat _unknownHeat = new(null, "heat unknown");

    public static string ReadName()
    {
        if (OperatingSystem.IsWindows())
        {
            return ReadNameOnWindows();
        }
        else if (OperatingSystem.IsMacOS())
        {
            return ReadNameOnMacOS();
        }
        else if (OperatingSystem.IsLinux())
        {
            return ReadNameOnLinux();
        }

        return "Unknown CPU";
    }

    public static string ReadLoad()
    {
        if (OperatingSystem.IsWindows())
        {
            return ReadLoadOnWindows();
        }
        else if (OperatingSystem.IsMacOS())
        {
            return ReadLoadOnMacOS();
        }
        else if (OperatingSystem.IsLinux())
        {
            return ReadLoadOnLinux();
        }

        return "load unknown";
    }

    public static Heat ReadHeat()
    {
        if (OperatingSystem.IsWindows())
        {
            return ReadHeatOnWindows();
        }
        else if (OperatingSystem.IsMacOS())
        {
            return ReadHeatOnMacOS();
        }
        else if (OperatingSystem.IsLinux())
        {
            return ReadHeatOnLinux();
        }

        return _unknownHeat;
    }

    private static string Read(string program, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(program, arguments)
        {
            RedirectStandardOutput = true
        };
        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return output;
    }
}
