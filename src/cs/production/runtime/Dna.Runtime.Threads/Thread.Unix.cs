// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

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
            _ = Unix.InitializeThreadAttributes(&attributes);
            _ = Unix.SetThreadStackSize(&attributes, StackSize);
            var result = Unix.CreateThread(&started, &attributes, &EnterOnUnix, start);
            _ = Unix.DestroyThreadAttributes(&attributes);
            thread = started;
            return result;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [UnmanagedCallersOnly]
    private static nint EnterOnUnix(nint start)
    {
        Span<byte> spareStack = stackalloc byte[App.SpareStackBytes];
        App.KeepStackForACrash(spareStack);
        Enter(start, out var function);
        var pool = TargetPlatform.IsMacOS ? ObjectiveC.PushAutoreleasePool() : 0;
        unsafe
        {
            function();
        }

        if (TargetPlatform.IsMacOS)
        {
            ObjectiveC.PopAutoreleasePool(pool);
        }

        App.KeepStackForACrash(default);
        return 0;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void SleepOnUnix(ThreadSleepTime time)
    {
        var remaining = default(ThreadSleepTime);
        unsafe
        {
            while (Unix.Sleep(&time, &remaining) == Interrupted && (remaining.Seconds > 0 || remaining.Nanoseconds > 0))
            {
                time = remaining;
            }
        }
    }
}
