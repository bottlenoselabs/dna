// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class StopSignals
{
    private const int InterruptSignal = 2;
    private const int TerminateSignal = 15;
    private const nint DefaultAction = 0;
    private const nint IgnoreAction = 1;
    private const short SignalFilter = -6;
    private const nuint ShutdownEvent = 1;

    private static int _queue = -1;
    private static Thread _watcher;
    private static SignalAction _interruptAction;
    private static SignalAction _terminateAction;

    [SupportedOSPlatform("macos")]
    private static Result InitializeOnMacOS()
    {
        _queue = KernelQueue.Create();
        if (_queue < 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "A kqueue to catch Ctrl+C and SIGTERM couldn't be made."u8);
        }

        Span<QueueEvent> changes = stackalloc QueueEvent[3];
        changes[0] = KernelQueue.CreateEvent(InterruptSignal, SignalFilter, KernelQueue.AddFlag, 0);
        changes[1] = KernelQueue.CreateEvent(TerminateSignal, SignalFilter, KernelQueue.AddFlag, 0);
        changes[2] = KernelQueue.CreateEvent(ShutdownEvent, KernelQueue.UserFilter, KernelQueue.AddFlag | KernelQueue.ClearFlag, 0);
        if (!KernelQueue.Change(_queue, changes))
        {
            CloseQueue();
            return new Error(ErrorCode.NativeFunctionFailed, "A kqueue couldn't be told to watch Ctrl+C and SIGTERM."u8);
        }

        var watcher = Thread.Start(&WatchOnMacOS, ThreadWork.Background);
        if (watcher.IsError)
        {
            CloseQueue();
            return watcher.Error;
        }

        _watcher = watcher.Value;
        _interruptAction = SetAction(InterruptSignal, IgnoreAction);
        _terminateAction = SetAction(TerminateSignal, IgnoreAction);
        return Result.Success;
    }

    [SupportedOSPlatform("macos")]
    private static void ShutdownOnMacOS()
    {
        RestoreAction(InterruptSignal, _interruptAction);
        RestoreAction(TerminateSignal, _terminateAction);
        Span<QueueEvent> changes = stackalloc QueueEvent[1];
        changes[0] = KernelQueue.CreateEvent(ShutdownEvent, KernelQueue.UserFilter, 0, KernelQueue.TriggerNote);
        _ = KernelQueue.Change(_queue, changes);
        _watcher.Join();
        _watcher = default;
        CloseQueue();
    }

    [SupportedOSPlatform("macos")]
    private static void WatchOnMacOS()
    {
        while (true)
        {
            if (!KernelQueue.WaitForEvent(_queue, out var caught))
            {
                _ = SetAction(InterruptSignal, DefaultAction);
                _ = SetAction(TerminateSignal, DefaultAction);
                return;
            }

            if (caught.Filter == KernelQueue.UserFilter)
            {
                return;
            }

            if (Request())
            {
                _ = SetAction(InterruptSignal, DefaultAction);
                _ = SetAction(TerminateSignal, DefaultAction);
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private static void CloseQueue()
    {
        if (_queue >= 0)
        {
            _ = Unix.Close(_queue);
            _queue = -1;
        }
    }

    [SupportedOSPlatform("macos")]
    private static SignalAction SetAction(int signal, nint handler)
    {
        var action = new SignalAction
        {
            Handler = handler
        };
        SignalAction previous;
        unsafe
        {
            _ = ChangeAction(signal, &action, &previous);
        }

        return previous;
    }

    [SupportedOSPlatform("macos")]
    private static void RestoreAction(int signal, SignalAction action)
    {
        unsafe
        {
            _ = ChangeAction(signal, &action, null);
        }
    }

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "sigaction")]
    private static unsafe partial int ChangeAction(
        int signal,
        SignalAction* action,
        SignalAction* previous);
}
