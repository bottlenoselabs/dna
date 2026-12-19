// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class StopSignals
{
    private const uint ControlCEvent = 0;
    private const uint ControlBreakEvent = 1;

    [SupportedOSPlatform("windows")]
    private static Result InitializeOnWindows()
    {
        unsafe
        {
            if (SetConsoleControlHandler(&OnConsoleControl, 1) == 0)
            {
                return new Error(ErrorCode.NativeFunctionFailed, "A handler for Ctrl+C couldn't be set."u8);
            }
        }

        return Result.Success;
    }

    [SupportedOSPlatform("windows")]
    private static void ShutdownOnWindows()
    {
        unsafe
        {
            _ = SetConsoleControlHandler(&OnConsoleControl, 0);
        }
    }

    [SupportedOSPlatform("windows")]
    internal static bool HandleConsoleControl(uint controlType)
    {
        var isRequested = Request();
        return isRequested && controlType is ControlCEvent or ControlBreakEvent;
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static int OnConsoleControl(uint controlType)
    {
        return HandleConsoleControl(controlType) ? 1 : 0;
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetConsoleCtrlHandler")]
    private static unsafe partial int SetConsoleControlHandler(
        delegate* unmanaged<uint, int> handler,
        int isAdded);
}
