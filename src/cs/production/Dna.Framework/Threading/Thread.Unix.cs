// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const int Interrupted = -1;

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
            if (OperatingSystem.IsMacOS())
            {
                SetUserInteractiveOnMacOS(&attributes);
            }

            var result = CreateThreadOnUnix(&started, &attributes, &EnterOnUnix, start);
            _ = DestroyAttributesOnUnix(&attributes);
            thread = started;
            return result;
        }
    }

    [UnmanagedCallersOnly]
    private static nint EnterOnUnix(nint start)
    {
        var function = Enter(start);
        var pool = OperatingSystem.IsMacOS() ? ObjectiveC.PushAutoreleasePool() : 0;
        unsafe
        {
            function();
        }

        if (OperatingSystem.IsMacOS())
        {
            ObjectiveC.PopAutoreleasePool(pool);
        }

        return 0;
    }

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

    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_init")]
    private static unsafe partial int InitializeAttributesOnUnix(ThreadAttributes* attributes);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_destroy")]
    private static unsafe partial int DestroyAttributesOnUnix(ThreadAttributes* attributes);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_setstacksize")]
    private static unsafe partial int SetStackSizeOnUnix(
        ThreadAttributes* attributes,
        nuint size);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_create")]
    private static unsafe partial int CreateThreadOnUnix(
        nint* thread,
        ThreadAttributes* attributes,
        delegate* unmanaged<nint, nint> function,
        nint argument);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_join")]
    private static safe partial int JoinOnUnix(
        nint thread,
        nint result);

    [LibraryImport(NativeLibraries.C, EntryPoint = "nanosleep")]
    private static unsafe partial int SleepForUnix(
        ThreadSleepTime* time,
        ThreadSleepTime* remaining);

    [LibraryImport(NativeLibraries.C, EntryPoint = "sched_yield")]
    private static safe partial int YieldOnUnix();
}
