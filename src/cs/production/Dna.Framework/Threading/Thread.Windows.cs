// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const uint WaitForever = 0xFFFFFFFF;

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

    private static void JoinOnWindows(nint thread)
    {
        _ = WaitForObjectOnWindows(thread, WaitForever);
        _ = CloseHandleOnWindows(thread);
    }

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

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateThread")]
    private static unsafe partial nint CreateThreadOnWindows(
        nint attributes,
        nuint stackSize,
        delegate* unmanaged<nint, uint> function,
        nint argument,
        uint flags,
        uint* id);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WaitForSingleObject")]
    private static safe partial uint WaitForObjectOnWindows(
        nint handle,
        uint milliseconds);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CloseHandle")]
    private static safe partial int CloseHandleOnWindows(nint handle);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLastError")]
    private static safe partial int GetLastErrorOnWindows();

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "Sleep")]
    private static safe partial void SleepOnWindows(uint milliseconds);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SwitchToThread")]
    private static safe partial int YieldOnWindows();

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentThreadId")]
    private static safe partial uint GetCurrentIdOnWindows();
}
