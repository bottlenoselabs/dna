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
    private const short UserFilter = -10;
    private const ushort AddFlag = 0x1;
    private const ushort ClearFlag = 0x20;
    private const uint TriggerNote = 0x01000000;
    private const nuint ShutdownEvent = 1;

    private static int _queue = -1;
    private static Thread _watcher;
    private static SignalAction _interruptAction;
    private static SignalAction _terminateAction;

    [SupportedOSPlatform("macos")]
    private static Result InitializeOnMacOS()
    {
        _queue = CreateQueue();
        if (_queue < 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "A kqueue to catch Ctrl+C and SIGTERM couldn't be made."u8);
        }

        Span<QueueEvent> changes = stackalloc QueueEvent[3];
        changes[0] = CreateEvent(InterruptSignal, SignalFilter, AddFlag, 0);
        changes[1] = CreateEvent(TerminateSignal, SignalFilter, AddFlag, 0);
        changes[2] = CreateEvent(ShutdownEvent, UserFilter, AddFlag | ClearFlag, 0);
        if (!ChangeQueue(changes))
        {
            CloseQueue();
            return new Error(ErrorCode.NativeFunctionFailed, "A kqueue couldn't be told to watch Ctrl+C and SIGTERM."u8);
        }

        var watcher = Thread.Start(&WatchOnMacOS);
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
        changes[0] = CreateEvent(ShutdownEvent, UserFilter, 0, TriggerNote);
        _ = ChangeQueue(changes);
        _watcher.Join();
        _watcher = default;
        CloseQueue();
    }

    private static void WatchOnMacOS()
    {
        QueueEvent caught;
        while (true)
        {
            unsafe
            {
                if (WaitForEvents(_queue, null, 0, &caught, 1, 0) < 0)
                {
                    _ = SetAction(InterruptSignal, DefaultAction);
                    _ = SetAction(TerminateSignal, DefaultAction);
                    return;
                }
            }

            if (caught.Filter == UserFilter)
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

    private static QueueEvent CreateEvent(
        nuint identifier,
        short filter,
        ushort flags,
        uint filterFlags)
    {
        return new QueueEvent
        {
            Identifier = identifier,
            Filter = filter,
            Flags = flags,
            FilterFlags = filterFlags
        };
    }

    private static bool ChangeQueue(Span<QueueEvent> changes)
    {
        fixed (QueueEvent* start = changes)
        {
            unsafe
            {
                return WaitForEvents(_queue, start, changes.Length, null, 0, 0) >= 0;
            }
        }
    }

    private static void CloseQueue()
    {
        if (_queue >= 0)
        {
            _ = Close(_queue);
            _queue = -1;
        }
    }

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

    private static void RestoreAction(int signal, SignalAction action)
    {
        unsafe
        {
            _ = ChangeAction(signal, &action, null);
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "kqueue")]
    private static safe partial int CreateQueue();

    [LibraryImport(NativeLibraries.C, EntryPoint = "kevent")]
    private static unsafe partial int WaitForEvents(
        int queue,
        QueueEvent* changes,
        int changeCount,
        QueueEvent* events,
        int eventCount,
        nint timeout);

    [LibraryImport(NativeLibraries.C, EntryPoint = "sigaction")]
    private static unsafe partial int ChangeAction(
        int signal,
        SignalAction* action,
        SignalAction* previous);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    private static safe partial int Close(int descriptor);
}
