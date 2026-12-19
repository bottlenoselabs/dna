// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const uint WaitForever = 0xFFFFFFFF;
    private const int ThreadPowerThrottling = 3;
    private const uint PowerThrottlingVersion = 1;
    private const uint ExecutionSpeedThrottling = 1;
    private const int LowestPriority = -2;

    [SupportedOSPlatform("windows")]
    private static int StartOnWindows(
        nint start,
        out nint thread)
    {
        unsafe
        {
            thread = CreateThreadOnWindows(0, StackSize, &EnterOnWindows, start, 0, null);
        }

        return thread != 0 ? 0 : GetLastErrorOnWindows();
    }

    [SupportedOSPlatform("windows")]
    private static void JoinOnWindows(nint thread)
    {
        _ = WaitForObjectOnWindows(thread, WaitForever);
        _ = Kernel32.CloseHandle(thread);
    }

    [SupportedOSPlatform("windows")]
    private static void SetCurrentWorkOnWindows(ThreadWork work)
    {
        if (work != ThreadWork.Background)
        {
            return;
        }

        var thread = GetCurrentOnWindows();
        var throttling = new Win32PowerThrottlingState
        {
            Version = PowerThrottlingVersion,
            ControlMask = ExecutionSpeedThrottling,
            StateMask = ExecutionSpeedThrottling
        };
        unsafe
        {
            _ = SetInformationOnWindows(thread, ThreadPowerThrottling, &throttling, (uint)sizeof(Win32PowerThrottlingState));
        }

        _ = SetPriorityOnWindows(thread, LowestPriority);
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static uint EnterOnWindows(nint start)
    {
        var function = Enter(start);
        unsafe
        {
            function();
        }

        return 0;
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateThread")]
    private static unsafe partial nint CreateThreadOnWindows(
        nint attributes,
        nuint stackSize,
        delegate* unmanaged<nint, uint> function,
        nint argument,
        uint flags,
        uint* id);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentThread")]
    private static safe partial nint GetCurrentOnWindows();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetThreadInformation")]
    private static unsafe partial int SetInformationOnWindows(
        nint thread,
        int informationClass,
        void* information,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetThreadPriority")]
    private static safe partial int SetPriorityOnWindows(
        nint thread,
        int priority);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WaitForSingleObject")]
    private static safe partial uint WaitForObjectOnWindows(
        nint handle,
        uint milliseconds);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLastError")]
    private static safe partial int GetLastErrorOnWindows();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "Sleep")]
    private static safe partial void SleepOnWindows(uint milliseconds);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SwitchToThread")]
    private static safe partial int YieldOnWindows();
}
