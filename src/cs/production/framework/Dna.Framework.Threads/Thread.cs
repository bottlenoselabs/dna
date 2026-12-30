// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const long NanosecondsPerMillisecond = 1_000_000;
    private const long NanosecondsPerSecond = 1_000_000_000;
    private const nuint StackSize = 8 * 1024 * 1024;

    [ThreadStatic]
    private static ulong _currentId;

    private readonly nint _value;
    private readonly ulong _id;

    private Thread(
        nint value,
        ulong id)
    {
        _value = value;
        _id = id;
    }

    public ulong Id => _id;

    public static ulong CurrentId
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get
        {
            if (_currentId == 0)
            {
                _currentId = GetCurrentIdFromSystem();
            }

            return _currentId;
        }
    }

    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public static bool IsMain => TargetPlatform.IsMacOS ? MacOS.IsMainThread() != 0 : TargetPlatform.IsLinux && GetCurrentIdOnLinux() == Linux.GetProcessId();

    internal static Result<Thread> Start(
        delegate*<void> function,
        ThreadWork work)
    {
        var start = new ThreadStart
        {
            Function = function,
            Work = work
        };
        int result;
        nint thread;
        unsafe
        {
            if (TargetPlatform.IsWindows)
            {
                result = StartOnWindows((nint)(&start), out thread);
            }
            else if (TargetPlatform.IsUnix)
            {
                result = StartOnUnix((nint)(&start), out thread);
            }
            else
            {
                return new Error(ErrorCode.NotSupported, "DNA can't start threads on this platform."u8);
            }
        }

        if (result != 0)
        {
            return Error.Create(ErrorCode.NativeFunctionFailed, "A thread couldn't be started: the system gave error {0}."u8, result);
        }

        var backOff = default(ThreadBackOff);
        while (Volatile.Read(ref start.IsStarted) == 0)
        {
            if (backOff.IsSpinning())
            {
                continue;
            }

            unsafe
            {
                ThreadSignal.Wait(&start.IsStarted, 0);
            }
        }

        return new Thread(thread, start.Id);
    }

    internal void Join()
    {
        if (TargetPlatform.IsWindows)
        {
            JoinOnWindows(_value);
            return;
        }

        if (TargetPlatform.IsUnix)
        {
            _ = Unix.JoinThread(_value, 0);
        }
    }

    internal static void Sleep(int milliseconds)
    {
        if (milliseconds <= 0)
        {
            return;
        }

        if (TargetPlatform.IsWindows)
        {
            Kernel32.Sleep((uint)milliseconds);
            return;
        }

        var nanoseconds = milliseconds * NanosecondsPerMillisecond;
        var time = new ThreadSleepTime
        {
            Seconds = nanoseconds / NanosecondsPerSecond,
            Nanoseconds = nanoseconds % NanosecondsPerSecond
        };
        if (TargetPlatform.IsUnix)
        {
            SleepOnUnix(time);
        }
        else if (TargetPlatform.IsBrowser)
        {
            SleepInBrowser(time);
        }
    }

    private static void Enter(nint argument)
    {
        unsafe
        {
            var start = (ThreadStart*)argument;
            var function = start->Function;
            SetCurrentWork(start->Work);
            start->Id = CurrentId;
            Volatile.Write(ref start->IsStarted, 1);
            ThreadSignal.WakeAll(&start->IsStarted);
            function();
        }
    }

    private static void SetCurrentWork(ThreadWork work)
    {
        if (TargetPlatform.IsMacOS)
        {
            SetCurrentWorkOnMacOS(work);
        }
        else if (TargetPlatform.IsWindows)
        {
            SetCurrentWorkOnWindows(work);
        }
        else if (TargetPlatform.IsLinux)
        {
            SetCurrentWorkOnLinux(work);
        }
    }

    private static ulong GetCurrentIdFromSystem()
    {
        if (TargetPlatform.IsWindows)
        {
            return Kernel32.GetCurrentThreadId();
        }

        if (TargetPlatform.IsMacOS)
        {
            return GetCurrentIdOnMacOS();
        }

        if (TargetPlatform.IsLinux)
        {
            return (ulong)GetCurrentIdOnLinux();
        }

        return TargetPlatform.IsBrowser ? OnlyIdInBrowser : 0;
    }
}
