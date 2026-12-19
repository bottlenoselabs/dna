// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const int Interrupted = -1;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int StartOnUnix(
        nint start,
        out nint thread)
    {
        ThreadAttributes attributes;
        nint started = 0;
        unsafe
        {
            _ = InitializeAttributesOnUnix(&attributes);
            _ = SetStackSizeOnUnix(&attributes, StackSize);
            var result = CreateThreadOnUnix(&started, &attributes, &EnterOnUnix, start);
            _ = DestroyAttributesOnUnix(&attributes);
            thread = started;
            return result;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [UnmanagedCallersOnly]
    private static nint EnterOnUnix(nint start)
    {
        var function = Enter(start);
        var pool = TargetPlatform.IsMacOS ? ObjectiveC.PushAutoreleasePool() : 0;
        unsafe
        {
            function();
        }

        if (TargetPlatform.IsMacOS)
        {
            ObjectiveC.PopAutoreleasePool(pool);
        }

        return 0;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void SleepOnUnix(ThreadSleepTime time)
    {
        var remaining = default(ThreadSleepTime);
        unsafe
        {
            while (SleepForUnix(&time, &remaining) == Interrupted && (remaining.Seconds > 0 || remaining.Nanoseconds > 0))
            {
                time = remaining;
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_init")]
    private static unsafe partial int InitializeAttributesOnUnix(ThreadAttributes* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_destroy")]
    private static unsafe partial int DestroyAttributesOnUnix(ThreadAttributes* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_setstacksize")]
    private static unsafe partial int SetStackSizeOnUnix(
        ThreadAttributes* attributes,
        nuint size);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_create")]
    private static unsafe partial int CreateThreadOnUnix(
        nint* thread,
        ThreadAttributes* attributes,
        delegate* unmanaged<nint, nint> function,
        nint argument);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_join")]
    private static safe partial int JoinOnUnix(
        nint thread,
        nint result);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "nanosleep")]
    private static unsafe partial int SleepForUnix(
        ThreadSleepTime* time,
        ThreadSleepTime* remaining);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "sched_yield")]
    private static safe partial int YieldOnUnix();
}
