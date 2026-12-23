// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

internal static partial class StopSignal
{
    private const uint ControlBreakEvent = 1;

    [SupportedOSPlatform("windows")]
    private static void SendOnWindows(Process process)
    {
        if (!SendConsoleControl(ControlBreakEvent, (uint)process.Id))
        {
            Console.WriteLine($"::error::Ctrl+Break couldn't be sent: {new Win32Exception().Message}");
        }
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport("kernel32", EntryPoint = "GenerateConsoleCtrlEvent", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SendConsoleControl(uint controlType, uint processGroupId);
}
