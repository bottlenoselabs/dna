// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Threads
{
    private const uint WaitForever = 0xFFFFFFFF;

    private static int StartOnWindows(
        delegate*<void> function,
        out nint thread)
    {
        unsafe
        {
            thread = CreateThreadOnWindows(0, StackSize, &EnterOnWindows, (nint)function, 0, null);
        }

        return thread != 0 ? 0 : GetLastErrorOnWindows();
    }

    private static void JoinOnWindows(nint thread)
    {
        _ = WaitForObjectOnWindows(thread, WaitForever);
        _ = CloseHandleOnWindows(thread);
    }

    [UnmanagedCallersOnly]
    private static uint EnterOnWindows(nint function)
    {
        unsafe
        {
            ((delegate*<void>)function)();
        }

        return 0;
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateThread")]
    private static unsafe partial nint CreateThreadOnWindows(
        nint attributes,
        nuint stackSize,
        delegate* unmanaged<nint, uint> function,
        nint argument,
        uint flags,
        uint* id);

    [LibraryImport("kernel32.dll", EntryPoint = "WaitForSingleObject")]
    private static safe partial uint WaitForObjectOnWindows(
        nint handle,
        uint milliseconds);

    [LibraryImport("kernel32.dll", EntryPoint = "CloseHandle")]
    private static safe partial int CloseHandleOnWindows(nint handle);

    [LibraryImport("kernel32.dll", EntryPoint = "GetLastError")]
    private static safe partial int GetLastErrorOnWindows();

    [LibraryImport("kernel32.dll", EntryPoint = "Sleep")]
    private static safe partial void SleepOnWindows(uint milliseconds);

    [LibraryImport("kernel32.dll", EntryPoint = "SwitchToThread")]
    private static safe partial int YieldOnWindows();

    [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
    private static safe partial uint GetCurrentIdOnWindows();
}
