// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

public readonly partial struct Thread
{
    private const uint WaitForever = 0xFFFFFFFF;
    private const int ThreadPowerThrottling = 3;
    private const uint PowerThrottlingVersion = 1;
    private const uint ExecutionSpeedThrottling = 1;

    [SupportedOSPlatform("windows")]
    private static int StartOnWindows(
        nint start,
        out nint thread)
    {
        unsafe
        {
            thread = Kernel32.CreateThread(0, StackSize, &EnterOnWindows, start, 0, null);
        }

        return thread != 0 ? 0 : Kernel32.GetLastError();
    }

    [SupportedOSPlatform("windows")]
    private static void JoinOnWindows(nint thread)
    {
        _ = Kernel32.WaitForHandle(thread, WaitForever);
        _ = Kernel32.CloseHandle(thread);
    }

    [SupportedOSPlatform("windows")]
    private static void SetCurrentWorkOnWindows(ThreadWork work)
    {
        if (work != ThreadWork.Background)
        {
            return;
        }

        var thread = Kernel32.GetCurrentThread();
        var throttling = new Win32PowerThrottlingState
        {
            Version = PowerThrottlingVersion,
            ControlMask = ExecutionSpeedThrottling,
            StateMask = ExecutionSpeedThrottling
        };
        unsafe
        {
            _ = Kernel32.SetThreadInformation(thread, ThreadPowerThrottling, &throttling, (uint)sizeof(Win32PowerThrottlingState));
        }
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static uint EnterOnWindows(nint start)
    {
        App.KeepStackForACrash(default);
        Enter(start, out var function);
        unsafe
        {
            function();
        }

        return 0;
    }
}
