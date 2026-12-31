// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

internal static partial class StopSignal
{
    public static void Send(Process process)
    {
        if (OperatingSystem.IsWindows())
        {
            SendOnWindows(process);
        }
        else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
        {
            _ = process.Signal(PosixSignal.SIGINT);
        }
    }
}
